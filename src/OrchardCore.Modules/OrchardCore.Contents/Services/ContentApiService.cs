using System.ComponentModel;
using System.Linq.Expressions;
using System.Reflection;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Options;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display;
using OrchardCore.ContentManagement.Handlers;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Contents.Models;
using OrchardCore.Contents.Security;
using OrchardCore.Contents.ViewModels;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.Json;
using OrchardCore.RemoteManagement;
using YesSql;
using YesSql.Filters.Nodes;
using YesSql.Services;

namespace OrchardCore.Contents.Services;

internal sealed class ContentApiService
{
    private const int AuthorizationBatchSize = 100;

    // The most versions read for a caller whose access has to be checked on each item.
    internal const int AuthorizationScanLimit = 5000;

    private static readonly JsonMergeSettings s_updateJsonMergeSettings = new()
    {
        MergeArrayHandling = MergeArrayHandling.Replace,
        MergeNullValueHandling = MergeNullValueHandling.Merge,
    };

    private static readonly string[] s_wellKnownContentItemProperties =
    [
        nameof(ContentItem.ContentItemId),
        nameof(ContentItem.ContentItemVersionId),
        nameof(ContentItem.ContentType),
        nameof(ContentItem.DisplayText),
        nameof(ContentItem.Latest),
        nameof(ContentItem.Published),
        nameof(ContentItem.ModifiedUtc),
        nameof(ContentItem.PublishedUtc),
        nameof(ContentItem.CreatedUtc),
        nameof(ContentItem.Owner),
        nameof(ContentItem.Author),
    ];

    private static readonly string[] s_contentManagerProperties =
    [
        nameof(ContentItem.Id),
        nameof(ContentItem.ContentItemVersionId),
        nameof(ContentItem.Latest),
        nameof(ContentItem.Published),
        nameof(ContentItem.ModifiedUtc),
        nameof(ContentItem.PublishedUtc),
        nameof(ContentItem.CreatedUtc),
        nameof(ContentItem.Author),
    ];

    private readonly IContentManager _contentManager;
    private readonly IContentDefinitionManager _contentDefinitionManager;
    private readonly IAuthorizationService _authorizationService;
    private readonly IUpdateModelAccessor _updateModelAccessor;
    private readonly ISession _session;
    private readonly DocumentJsonSerializerOptions _serializerOptions;
    private readonly IContentItemDisplayManager _contentItemDisplayManager;
    private readonly IDisplayHelper _displayHelper;
    private readonly ContentOptions _contentOptions;
    private readonly IContentsAdminListFilterParser _contentsAdminListFilterParser;
    private readonly IContentsAdminListQueryService _contentsAdminListQueryService;

    public ContentApiService(
        IContentManager contentManager,
        IContentDefinitionManager contentDefinitionManager,
        IAuthorizationService authorizationService,
        IUpdateModelAccessor updateModelAccessor,
        ISession session,
        IOptions<DocumentJsonSerializerOptions> serializerOptions,
        IContentItemDisplayManager contentItemDisplayManager,
        IDisplayHelper displayHelper,
        IOptions<ContentOptions> contentOptions,
        IContentsAdminListFilterParser contentsAdminListFilterParser,
        IContentsAdminListQueryService contentsAdminListQueryService)
    {
        _contentManager = contentManager;
        _contentDefinitionManager = contentDefinitionManager;
        _authorizationService = authorizationService;
        _updateModelAccessor = updateModelAccessor;
        _session = session;
        _serializerOptions = serializerOptions.Value;
        _contentItemDisplayManager = contentItemDisplayManager;
        _displayHelper = displayHelper;
        _contentOptions = contentOptions.Value;
        _contentsAdminListFilterParser = contentsAdminListFilterParser;
        _contentsAdminListQueryService = contentsAdminListQueryService;
    }

    public JsonSerializerOptions SerializerOptions => _serializerOptions.SerializerOptions;

    /// <summary>
    /// Maps the value of the sort parameter of the list to the order of the admin list.
    /// </summary>
    /// <returns><see langword="false"/> when the value isn't supported.</returns>
    internal static bool TryParseOrder(string sort, out ContentsOrder order)
    {
        switch (sort?.ToLowerInvariant())
        {
            case null or "" or "modifiedutc":
                order = ContentsOrder.Modified;
                return true;
            case "publishedutc":
                order = ContentsOrder.Published;
                return true;
            case "displaytext":
                order = ContentsOrder.Title;
                return true;
            default:
                order = default;
                return false;
        }
    }

    public async Task<ContentItemsResponse> ListAsync(ClaimsPrincipal user, string contentType, string status, int skip, int take, string filter = null, ContentsOrder order = ContentsOrder.Modified)
    {
        take = Math.Clamp(take, 1, 100);
        skip = Math.Max(skip, 0);

        var typeDefinitions = string.IsNullOrWhiteSpace(contentType)
            ? await _contentDefinitionManager.ListTypeDefinitionsAsync()
            : [await _contentDefinitionManager.GetTypeDefinitionAsync(contentType)];

        typeDefinitions = typeDefinitions.Where(x => x is not null).ToArray();

        var allowedTypes = new List<string>();
        foreach (var definition in typeDefinitions)
        {
            if (await _authorizationService.AuthorizeContentTypeAsync(user, CommonPermissions.ListContent, definition.Name))
            {
                allowedTypes.Add(definition.Name);
            }
        }

        var response = new ContentItemsResponse { Skip = skip, Take = take };
        if (allowedTypes.Count == 0)
        {
            return response;
        }

        var normalizedStatus = status?.ToLowerInvariant();

        // Only per-item permissions, like viewing one's own items, require reading the items to filter them.
        if (await CanViewAllItemsAsync(user, typeDefinitions.Where(definition => allowedTypes.Contains(definition.Name)), normalizedStatus))
        {
            var query = await CreateListQueryAsync(allowedTypes, contentType, normalizedStatus, filter, order);
            response.TotalCount = await query.CountAsync();
            response.Items = (await query.Skip(skip).Take(take).ListAsync()).ToList();
            return response;
        }

        return await ScanAuthorizedItemsAsync(
            async offset => await (await CreateListQueryAsync(allowedTypes, contentType, normalizedStatus, filter, order)).Skip(offset).Take(AuthorizationBatchSize).ListAsync(),
            contentItem => CanViewContentItemAsync(_authorizationService, user, contentItem),
            skip,
            take);
    }

    private async Task<IQuery<ContentItem>> CreateListQueryAsync(List<string> contentTypes, string contentType, string status, string filter, ContentsOrder order)
    {
        if (string.IsNullOrWhiteSpace(filter))
        {
            var query = _session.Query<ContentItem, ContentItemIndex>(index => index.ContentType.IsIn(contentTypes.ToArray()));
            query = status switch
            {
                "draft" => query.Where(index => index.Latest && !index.Published),
                "latest" => query.Where(index => index.Latest),
                _ => query.Where(index => index.Published),
            };

            return order switch
            {
                ContentsOrder.Published => query.OrderByDescending(index => index.PublishedUtc).ThenBy(index => index.Id),
                ContentsOrder.Title => query.OrderBy(index => index.DisplayText).ThenBy(index => index.Id),
                _ => query.OrderByDescending(index => index.ModifiedUtc).ThenBy(index => index.Id),
            };
        }

        // The filter syntax of the admin list. The status, type and sort of the request replace the ones of the filter,
        // and its terms can only narrow the content types the caller was authorized to list.
        var filterResult = _contentsAdminListFilterParser.Parse(filter);
        filterResult.TryAddOrReplace(new NamedTermNode("status", new UnaryNode(GetFilterStatus(status).ToString(), OperateNodeQuotes.None)));
        filterResult.TryAddOrReplace(new NamedTermNode("sort", new UnaryNode(order.ToString(), OperateNodeQuotes.None)));
        if (!string.IsNullOrWhiteSpace(contentType))
        {
            filterResult.TryAddOrReplace(new ContentTypeFilterNode(contentType));
        }

        var filtered = await _contentsAdminListQueryService.QueryAsync(new ContentOptionsViewModel { FilterResult = filterResult }, NoopUpdateModel.Instance);

        return filtered.With<ContentItemIndex>(index => index.ContentType.IsIn(contentTypes.ToArray()));
    }

    private static ContentsStatus GetFilterStatus(string status)
        => status switch
        {
            "draft" => ContentsStatus.Draft,
            "latest" => ContentsStatus.Latest,
            _ => ContentsStatus.Published,
        };

    /// <summary>
    /// Reads a page of the items a caller can view, when that can only be checked on each item. The scan stops as soon
    /// as an item is known to exist after the page, or at <paramref name="scanLimit"/>. The total is then the number of
    /// items the caller can view among the ones read, and <see cref="ContentItemsResponse.TotalCountIsEstimate"/> is set.
    /// </summary>
    internal static async Task<ContentItemsResponse> ScanAuthorizedItemsAsync(
        Func<int, Task<IEnumerable<ContentItem>>> loadBatchAsync,
        Func<ContentItem, Task<bool>> canViewAsync,
        int skip,
        int take,
        int scanLimit = AuthorizationScanLimit)
    {
        var response = new ContentItemsResponse { Skip = skip, Take = take };
        var offset = 0;

        while (true)
        {
            var batch = (await loadBatchAsync(offset)).ToArray();
            foreach (var contentItem in batch)
            {
                if (!await canViewAsync(contentItem))
                {
                    continue;
                }

                if (response.TotalCount >= skip && response.Items.Count < take)
                {
                    response.Items.Add(contentItem);
                }

                response.TotalCount++;
            }

            offset += batch.Length;

            if (batch.Length < AuthorizationBatchSize)
            {
                return response;
            }

            if ((long)skip + take < response.TotalCount || offset >= scanLimit)
            {
                response.TotalCountIsEstimate = true;
                return response;
            }
        }
    }

    public async Task<ContentItem> GetAsync(string contentItemId, string version)
    {
        var options = GetVersionOptions(version, defaultToPublished: true);
        return await _contentManager.GetAsync(contentItemId, options);
    }

    /// <summary>
    /// Gets the latest version of a content item, which an update replaces, when the user can edit it.
    /// </summary>
    public async Task<ContentItem> GetEditableAsync(ClaimsPrincipal user, string contentItemId)
    {
        var contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Latest);

        return contentItem is not null && await _authorizationService.AuthorizeAsync(user, CommonPermissions.EditContent, contentItem)
            ? contentItem
            : null;
    }

    /// <summary>
    /// Gets the state of a content item that an update replaces, from which its entity tag is computed. The properties
    /// set by the content manager are left out, so a draft has the version of the content it was created from.
    /// </summary>
    public JsonObject GetVersionedState(ContentItem contentItem)
    {
        var state = JsonSerializer.SerializeToNode(contentItem, SerializerOptions).AsObject();
        foreach (var propertyName in s_contentManagerProperties)
        {
            state.Remove(propertyName);
        }

        return state;
    }

    public async Task<ContentItem> SaveAsync(ClaimsPrincipal user, ContentItem model, bool publish, bool allowCreate, bool allowUpdate, string contentItemId = null, JsonObject payload = null)
    {
        if (model is null)
        {
            return null;
        }

        var modelState = _updateModelAccessor.ModelUpdater.ModelState;
        if (!string.IsNullOrWhiteSpace(contentItemId))
        {
            if (!string.IsNullOrWhiteSpace(model.ContentItemId) && !string.Equals(model.ContentItemId, contentItemId, StringComparison.Ordinal))
            {
                modelState.AddModelError(nameof(ContentItem.ContentItemId), "The content item id in the request body must match the route value.");
                return model;
            }

            model.ContentItemId = contentItemId;
        }

        var contentItem = string.IsNullOrWhiteSpace(model.ContentItemId)
            ? null
            : await _contentManager.GetAsync(model.ContentItemId, VersionOptions.Latest);

        if (contentItem is null)
        {
            if (!allowCreate)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(model.ContentType) || await _contentDefinitionManager.GetTypeDefinitionAsync(model.ContentType) is null)
            {
                modelState.AddModelError(nameof(ContentItem.ContentType), "ContentType is required and must name an existing content type.");
                return model;
            }

            contentItem = await _contentManager.NewAsync(model.ContentType);
            if (!string.IsNullOrWhiteSpace(model.ContentItemId))
            {
                contentItem.ContentItemId = model.ContentItemId;
            }

            if (!await _authorizationService.AuthorizeAsync(user, CommonPermissions.EditContent, contentItem)
                || (publish && !await _authorizationService.AuthorizeAsync(user, CommonPermissions.PublishContent, contentItem)))
            {
                return modelState.IsValid ? new ContentItem { ContentItemId = string.Empty } : null;
            }

            await ValidatePayloadAsync(payload, model, contentItem.ContentType, modelState);
            if (!modelState.IsValid)
            {
                return contentItem;
            }

            if (!await PrepareOwnershipAsync(_authorizationService, user, model, contentItem))
            {
                return modelState.IsValid ? new ContentItem { ContentItemId = string.Empty } : null;
            }

            contentItem.Merge(model);

            // The payload can add content whose edition or publication requires more permissions, like Liquid.
            if (!await _authorizationService.AuthorizeAsync(user, CommonPermissions.EditContent, contentItem)
                || (publish && !await _authorizationService.AuthorizeAsync(user, CommonPermissions.PublishContent, contentItem)))
            {
                await _session.CancelAsync();
                return new ContentItem { ContentItemId = string.Empty };
            }

            var validationResult = await _contentManager.ValidateAsync(contentItem);
            if (!validationResult.Succeeded)
            {
                AddValidationErrorsToModelState(validationResult, modelState);
                await _session.CancelAsync();
                return contentItem;
            }

            await _contentManager.CreateAsync(contentItem, VersionOptions.Draft);
        }
        else
        {
            if (!await _authorizationService.AuthorizeAsync(user, CommonPermissions.EditContent, contentItem)
                || (publish && !await _authorizationService.AuthorizeAsync(user, CommonPermissions.PublishContent, contentItem)))
            {
                return new ContentItem { ContentItemId = string.Empty };
            }

            if (!string.IsNullOrWhiteSpace(contentItemId) && !string.Equals(model.ContentItemId, contentItemId, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(model.ContentItemId))
            {
                modelState.AddModelError(nameof(ContentItem.ContentItemId), "The content item id in the request body must match the route value.");
                return contentItem;
            }

            if (!string.IsNullOrWhiteSpace(model.ContentType) && !string.Equals(model.ContentType, contentItem.ContentType, StringComparison.OrdinalIgnoreCase))
            {
                modelState.AddModelError(nameof(ContentItem.ContentType), "The content type cannot be changed.");
                return contentItem;
            }

            await ValidatePayloadAsync(payload, model, contentItem.ContentType, modelState);
            if (!modelState.IsValid)
            {
                return contentItem;
            }

            if (!await PrepareOwnershipAsync(_authorizationService, user, model, contentItem))
            {
                return new ContentItem { ContentItemId = string.Empty };
            }

            // Check the merged document on a detached copy so malformed data
            // retained from an earlier write cannot bypass validation.
            var candidate = contentItem.Clone();
            candidate.Merge(model, s_updateJsonMergeSettings);

            // The payload can add content whose edition or publication requires more permissions, like Liquid.
            if (!await _authorizationService.AuthorizeAsync(user, CommonPermissions.EditContent, candidate)
                || (publish && !await _authorizationService.AuthorizeAsync(user, CommonPermissions.PublishContent, candidate)))
            {
                return new ContentItem { ContentItemId = string.Empty };
            }

            await ValidatePayloadAsync(null, candidate, candidate.ContentType, modelState);
            if (!modelState.IsValid)
            {
                return contentItem;
            }

            if (!allowUpdate)
            {
                if (!MatchesRequestedContent(contentItem, model))
                {
                    modelState.AddModelError(nameof(ContentItem.ContentItemId), "A content item with this id already exists with different content.");
                }

                return contentItem;
            }

            if (contentItem.Published == publish && MatchesRequestedContent(contentItem, model))
            {
                return contentItem;
            }

            contentItem = await _contentManager.GetAsync(model.ContentItemId, VersionOptions.DraftRequired);
            contentItem.Merge(model, s_updateJsonMergeSettings);
            await _contentManager.UpdateAsync(contentItem);

            var validationResult = await _contentManager.ValidateAsync(contentItem);
            if (!validationResult.Succeeded)
            {
                AddValidationErrorsToModelState(validationResult, modelState);
                await _session.CancelAsync();
                return contentItem;
            }
        }

        // The handlers trigger workflow content events, and a content task executed inline can add model errors.
        if (!modelState.IsValid)
        {
            return contentItem;
        }

        if (publish)
        {
            await _contentManager.PublishAsync(contentItem);
        }
        else
        {
            await _contentManager.SaveDraftAsync(contentItem);
        }

        return contentItem;
    }

    internal Task ValidatePayloadAsync(JsonObject payload, ContentItem model, string contentType, ModelStateDictionary errors)
        => new ContentPayloadValidator(_contentDefinitionManager, _contentOptions).ValidateAsync(
            payload ?? JsonSerializer.SerializeToNode(model, SerializerOptions).AsObject(), contentType, errors);

    private static Dictionary<string, string[]> ToErrors(ModelStateDictionary modelState)
        => modelState.ToDictionary(entry => entry.Key, entry => entry.Value.Errors.Select(error => error.ErrorMessage).ToArray());

    public async Task<ContentItemValidationResponse> ValidateAsync(ClaimsPrincipal user, ContentItem model, string contentItemId = null, JsonObject payload = null)
    {
        if (model is null)
        {
            return null;
        }

        var modelState = new ModelStateDictionary();
        if (!string.IsNullOrWhiteSpace(contentItemId) && !string.IsNullOrWhiteSpace(model.ContentItemId)
            && !string.Equals(contentItemId, model.ContentItemId, StringComparison.Ordinal))
        {
            modelState.AddModelError(nameof(ContentItem.ContentItemId), "The content item id in the request body must match the route value.");
            return new ContentItemValidationResponse { Errors = ToErrors(modelState) };
        }

        ContentItem contentItem;

        if (!string.IsNullOrWhiteSpace(contentItemId) || !string.IsNullOrWhiteSpace(model.ContentItemId))
        {
            var id = contentItemId ?? model.ContentItemId;
            contentItem = await _contentManager.GetAsync(id, VersionOptions.Latest);
            if (contentItem is null)
            {
                return null;
            }

            if (!await _authorizationService.AuthorizeAsync(user, CommonPermissions.EditContent, contentItem))
            {
                return new ContentItemValidationResponse();
            }

            await ValidatePayloadAsync(payload, model, contentItem.ContentType, modelState);
            if (!modelState.IsValid)
            {
                return new ContentItemValidationResponse { Errors = ToErrors(modelState) };
            }

            if (!await PrepareOwnershipAsync(_authorizationService, user, model, contentItem))
            {
                return new ContentItemValidationResponse();
            }

            if (!string.IsNullOrWhiteSpace(model.ContentType) && !string.Equals(model.ContentType, contentItem.ContentType, StringComparison.Ordinal))
            {
                return new ContentItemValidationResponse
                {
                    Errors = new Dictionary<string, string[]> { [nameof(ContentItem.ContentType)] = ["The content type cannot be changed."] },
                };
            }

            // Validation works on a detached copy, without creating a draft or firing update workflows.
            contentItem = JsonSerializer.Deserialize<ContentItem>(JsonSerializer.Serialize(contentItem, SerializerOptions), SerializerOptions);
            contentItem.Merge(model, s_updateJsonMergeSettings);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(model.ContentType) || await _contentDefinitionManager.GetTypeDefinitionAsync(model.ContentType) is null)
            {
                modelState.AddModelError(nameof(ContentItem.ContentType), "ContentType is required and must name an existing content type.");
                return new ContentItemValidationResponse { Errors = ToErrors(modelState) };
            }

            contentItem = await _contentManager.NewAsync(model.ContentType);
            if (!await _authorizationService.AuthorizeAsync(user, CommonPermissions.EditContent, contentItem))
            {
                return new ContentItemValidationResponse();
            }

            await ValidatePayloadAsync(payload, model, contentItem.ContentType, modelState);
            if (!modelState.IsValid)
            {
                return new ContentItemValidationResponse { Errors = ToErrors(modelState) };
            }

            if (!await PrepareOwnershipAsync(_authorizationService, user, model, contentItem))
            {
                return new ContentItemValidationResponse();
            }

            contentItem.Merge(model);
        }

        await ValidatePayloadAsync(null, contentItem, contentItem.ContentType, modelState);
        if (!modelState.IsValid)
        {
            return new ContentItemValidationResponse { Errors = ToErrors(modelState) };
        }

        var validationResult = await _contentManager.ValidateAsync(contentItem);
        if (!validationResult.Succeeded)
        {
            AddValidationErrorsToModelState(validationResult, modelState);
        }

        await _session.CancelAsync();

        return new ContentItemValidationResponse
        {
            IsValid = modelState.IsValid,
            Errors = modelState.ToDictionary(entry => entry.Key, entry => entry.Value.Errors.Select(x => x.ErrorMessage).ToArray()),
        };
    }

    // Published items need the view permission and the others the preview one, see CanViewContentItemAsync().
    // The permissions of a content type are evaluated without an item, so owning an item doesn't count.
    private async Task<bool> CanViewAllItemsAsync(ClaimsPrincipal user, IEnumerable<ContentTypeDefinition> definitions, string status)
    {
        foreach (var definition in definitions)
        {
            if ((status is not "draft" && !await _authorizationService.AuthorizeAsync(user, ContentTypePermissionsHelper.CreateDynamicPermissionOf(CommonPermissions.ViewContent, definition)))
                || (status is "draft" or "latest" && !await _authorizationService.AuthorizeAsync(user, ContentTypePermissionsHelper.CreateDynamicPermissionOf(CommonPermissions.PreviewContent, definition))))
            {
                return false;
            }
        }

        return true;
    }

    internal static Task<bool> CanViewContentItemAsync(
        IAuthorizationService authorizationService,
        ClaimsPrincipal user,
        ContentItem contentItem)
    {
        var permission = contentItem.Published ? CommonPermissions.ViewContent : CommonPermissions.PreviewContent;
        return authorizationService.AuthorizeAsync(user, permission, contentItem);
    }

    internal static async Task<bool> PrepareOwnershipAsync(
        IAuthorizationService authorizationService,
        ClaimsPrincipal user,
        ContentItem model,
        ContentItem contentItem)
    {
        model.Author = contentItem.Author;

        if (string.IsNullOrEmpty(model.Owner))
        {
            model.Owner = contentItem.Owner;
            return true;
        }

        return string.Equals(model.Owner, contentItem.Owner, StringComparison.Ordinal) ||
            await authorizationService.AuthorizeAsync(user, CommonPermissions.EditContentOwner, contentItem);
    }

    internal static bool MatchesRequestedContent(ContentItem contentItem, ContentItem model)
    {
        if (!string.IsNullOrWhiteSpace(model.ContentType) &&
            !string.Equals(contentItem.ContentType, model.ContentType, StringComparison.Ordinal))
        {
            return false;
        }

        if (model.DisplayText is not null &&
            !string.Equals(contentItem.DisplayText, model.DisplayText, StringComparison.Ordinal))
        {
            return false;
        }

        if (model.Owner is not null &&
            !string.Equals(contentItem.Owner, model.Owner, StringComparison.Ordinal))
        {
            return false;
        }

        var requestedContent = JsonSerializer.SerializeToNode(model)?.AsObject() ?? [];
        var existingContent = JsonSerializer.SerializeToNode(contentItem)?.AsObject() ?? [];
        foreach (var propertyName in s_wellKnownContentItemProperties)
        {
            requestedContent.Remove(propertyName);
            existingContent.Remove(propertyName);
        }

        foreach (var property in requestedContent)
        {
            if (!JsonNode.DeepEquals(existingContent[property.Key], property.Value))
            {
                return false;
            }
        }

        return true;
    }

    public async Task<ContentItem> CreateDraftAsync(ClaimsPrincipal user, string contentItemId)
    {
        var contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Latest);
        if (contentItem is null)
        {
            return null;
        }

        if (!await _authorizationService.AuthorizeAsync(user, CommonPermissions.EditContent, contentItem))
        {
            return new ContentItem { ContentItemId = string.Empty };
        }

        contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.DraftRequired);
        await _contentManager.SaveDraftAsync(contentItem);
        return contentItem;
    }

    public async Task<ContentItem> PublishAsync(ClaimsPrincipal user, string contentItemId)
    {
        var contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Draft);
        if (contentItem is null)
        {
            contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Published);
            if (contentItem is null)
            {
                return null;
            }

            return await _authorizationService.AuthorizeAsync(user, CommonPermissions.PublishContent, contentItem)
                ? contentItem
                : new ContentItem { ContentItemId = string.Empty };
        }

        if (!await _authorizationService.AuthorizeAsync(user, CommonPermissions.PublishContent, contentItem))
        {
            return new ContentItem { ContentItemId = string.Empty };
        }

        await _contentManager.PublishAsync(contentItem);
        return contentItem;
    }

    public async Task<ContentItem> UnpublishAsync(ClaimsPrincipal user, string contentItemId)
    {
        var contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Published);
        if (contentItem is null)
        {
            contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Latest);
            if (contentItem is null)
            {
                return null;
            }

            return await _authorizationService.AuthorizeAsync(user, CommonPermissions.PublishContent, contentItem)
                ? contentItem
                : new ContentItem { ContentItemId = string.Empty };
        }

        if (!await _authorizationService.AuthorizeAsync(user, CommonPermissions.PublishContent, contentItem))
        {
            return new ContentItem { ContentItemId = string.Empty };
        }

        await _contentManager.UnpublishAsync(contentItem);
        return await _contentManager.GetAsync(contentItemId, VersionOptions.Latest);
    }

    public async Task<ContentItem> DeleteAsync(ClaimsPrincipal user, string contentItemId)
    {
        var contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Latest);
        if (contentItem is null)
        {
            return null;
        }

        if (!await _authorizationService.AuthorizeAsync(user, CommonPermissions.DeleteContent, contentItem))
        {
            return new ContentItem { ContentItemId = string.Empty };
        }

        await _contentManager.RemoveAsync(contentItem);
        return contentItem;
    }

    public async Task<ContentItem> CloneAsync(ClaimsPrincipal user, string contentItemId)
    {
        var contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Latest);
        if (contentItem is null)
        {
            return null;
        }

        if (!await _authorizationService.AuthorizeAsync(user, CommonPermissions.CloneContent, contentItem))
        {
            return new ContentItem { ContentItemId = string.Empty };
        }

        return await _contentManager.CloneAsync(contentItem);
    }

    public async Task<ContentItem> DiscardDraftAsync(ClaimsPrincipal user, string contentItemId)
    {
        var contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Latest);
        if (contentItem is null || contentItem.Published)
        {
            return null;
        }

        if (!await _authorizationService.AuthorizeAsync(user, CommonPermissions.DeleteContent, contentItem))
        {
            return new ContentItem { ContentItemId = string.Empty };
        }

        await _contentManager.DiscardDraftAsync(contentItem);
        return contentItem;
    }

    /// <summary>
    /// Applies a lifecycle action to each content item, with the authorization of that action on each item.
    /// A content item that is unknown or forbidden is reported and doesn't stop the others.
    /// </summary>
    public async Task<ContentItemsBulkResponse> BulkAsync(ClaimsPrincipal user, string action, IEnumerable<string> contentItemIds)
    {
        var response = new ContentItemsBulkResponse { Action = action };

        foreach (var contentItemId in contentItemIds.Distinct(StringComparer.Ordinal))
        {
            var contentItem = action switch
            {
                "publish" => await PublishAsync(user, contentItemId),
                "unpublish" => await UnpublishAsync(user, contentItemId),
                "delete" => await DeleteAsync(user, contentItemId),
                _ => throw new ArgumentOutOfRangeException(nameof(action)),
            };

            response.Results.Add(new ContentItemBulkResult
            {
                ContentItemId = contentItemId,
                Status = contentItem is null ? 404 : IsForbidden(contentItem) ? 403 : 200,
            });
        }

        return response;
    }

    public async Task<ContentItemRenderResponse> RenderAsync(ClaimsPrincipal user, string contentItemId, string version, string displayType)
    {
        var contentItem = await _contentManager.GetAsync(contentItemId, GetVersionOptions(version, defaultToPublished: true));
        if (contentItem is null)
        {
            return null;
        }

        var permission = contentItem.Published ? CommonPermissions.ViewContent : CommonPermissions.PreviewContent;
        if (!await _authorizationService.AuthorizeAsync(user, permission, contentItem))
        {
            return new ContentItemRenderResponse { ContentItemId = string.Empty };
        }

        var shape = await _contentItemDisplayManager.BuildDisplayAsync(contentItem, _updateModelAccessor.ModelUpdater, displayType ?? "Detail");
        var html = await _displayHelper.ShapeExecuteAsync(shape);

        using var writer = new StringWriter();
        html.WriteTo(writer, HtmlEncoder.Default);

        return new ContentItemRenderResponse
        {
            ContentItemId = contentItem.ContentItemId,
            ContentItemVersionId = contentItem.ContentItemVersionId,
            DisplayType = displayType ?? "Detail",
            Html = writer.ToString(),
        };
    }

    public async Task<ContentItemSchemaResponse> GetSchemaAsync(string contentType)
    {
        var definition = await _contentDefinitionManager.GetTypeDefinitionAsync(contentType);
        if (definition is null)
        {
            return null;
        }

        return new ContentItemSchemaResponse
        {
            ContentType = contentType,
            Schema = ContentItemSchemaBuilder.BuildSchema(definition, _contentOptions, _serializerOptions.SerializerOptions),
        };
    }

    public static bool IsForbidden(ContentItem contentItem)
        => contentItem is not null && contentItem.ContentItemId == string.Empty;

    public static bool IsForbidden(ContentItemValidationResponse response)
        => response is not null && !response.IsValid && response.Errors.Count == 0;

    public static bool IsForbidden(ContentItemRenderResponse response)
        => response is not null && response.ContentItemId == string.Empty;

    private static VersionOptions GetVersionOptions(string version, bool defaultToPublished)
        => version?.ToLowerInvariant() switch
        {
            "draft" => VersionOptions.Draft,
            "latest" => VersionOptions.Latest,
            _ => defaultToPublished ? VersionOptions.Published : VersionOptions.Latest,
        };

    private static void AddValidationErrorsToModelState(ContentValidateResult result, ModelStateDictionary modelState)
    {
        foreach (var error in result.Errors)
        {
            if (error.MemberNames != null && error.MemberNames.Any())
            {
                foreach (var memberName in error.MemberNames)
                {
                    modelState.AddModelError(memberName, error.ErrorMessage);
                }
            }
            else
            {
                modelState.AddModelError(string.Empty, error.ErrorMessage);
            }
        }
    }

    // The admin list filters that read their values from a form have none here.
    private sealed class NoopUpdateModel : IUpdateModel
    {
        public static NoopUpdateModel Instance { get; } = new();

        public ModelStateDictionary ModelState { get; } = new();

        public Task<bool> TryUpdateModelAsync<TModel>(TModel model) where TModel : class => Task.FromResult(false);
        public Task<bool> TryUpdateModelAsync<TModel>(TModel model, string prefix) where TModel : class => Task.FromResult(false);
        public Task<bool> TryUpdateModelAsync<TModel>(TModel model, string prefix, params Expression<Func<TModel, object>>[] includeExpressions) where TModel : class => Task.FromResult(false);
        public bool TryValidateModel(object model) => true;
        public bool TryValidateModel(object model, string prefix) => true;
    }
}

internal sealed class ContentRemoteManagementCapabilityProvider : IRemoteManagementCapabilityProvider
{
    public ValueTask<IEnumerable<RemoteManagementCapability>> GetCapabilitiesAsync() =>
        ValueTask.FromResult<IEnumerable<RemoteManagementCapability>>(
            [
                new RemoteManagementCapability
                {
                    Id = "content-items",
                    Version = $"{RemoteManagementConstants.ProtocolMajorVersion}.{RemoteManagementConstants.ProtocolMinorVersion}",
                    DisplayName = "Content Items",
                },
            ]);
}

/// <summary>
/// Builds JSON schemas for content items from their content type definitions.
/// </summary>
public static class ContentItemSchemaBuilder
{
    /// <summary>
    /// Builds a JSON schema for a content item with the supplied definition.
    /// </summary>
    /// <param name="definition">The content type definition.</param>
    /// <param name="contentOptions">The registered content part and field types.</param>
    /// <param name="serializerOptions">The JSON serializer options.</param>
    /// <returns>The generated JSON schema.</returns>
    public static JsonObject BuildSchema(
        ContentTypeDefinition definition,
        ContentOptions contentOptions,
        JsonSerializerOptions serializerOptions)
    {
        var schema = GetJsonSchema(typeof(ContentItemSchema), serializerOptions);
        var properties = (JsonObject)schema["properties"];

        foreach (var part in definition.Parts)
        {
            var partSchema = CreateContentPartSchema(part.PartDefinition, contentOptions, serializerOptions);
            RebaseLocalReferences(partSchema, $"/properties/{EscapeJsonPointerSegment(part.Name)}");
            properties[part.Name] = partSchema;
        }

        var contentTypeProperty = GetJsonPropertyName(nameof(ContentItemSchema.ContentType), serializerOptions);
        properties[contentTypeProperty]["const"] = definition.Name;
        SetReadOnly(properties, GetJsonPropertyName(nameof(ContentItemSchema.ContentItemId), serializerOptions));
        SetReadOnly(properties, GetJsonPropertyName(nameof(ContentItemSchema.ContentItemVersionId), serializerOptions));
        SetReadOnly(properties, GetJsonPropertyName(nameof(ContentItemSchema.Published), serializerOptions));
        SetReadOnly(properties, GetJsonPropertyName(nameof(ContentItemSchema.Latest), serializerOptions));
        SetReadOnly(properties, GetJsonPropertyName(nameof(ContentItemSchema.ModifiedUtc), serializerOptions));
        SetReadOnly(properties, GetJsonPropertyName(nameof(ContentItemSchema.PublishedUtc), serializerOptions));
        SetReadOnly(properties, GetJsonPropertyName(nameof(ContentItemSchema.CreatedUtc), serializerOptions));

        schema["$schema"] = "https://json-schema.org/draft/2020-12/schema";
        schema["title"] = definition.DisplayName;
        schema["required"] = new JsonArray(contentTypeProperty);
        schema["additionalProperties"] = true;

        return schema;
    }

    private static JsonObject CreateContentPartSchema(
        ContentPartDefinition definition,
        ContentOptions contentOptions,
        JsonSerializerOptions serializerOptions)
    {
        var schema = GetJsonSchema(GetContentPartType(definition.Name, contentOptions), serializerOptions);
        var properties = schema["properties"] as JsonObject;

        if (properties is null)
        {
            properties = [];
            schema["properties"] = properties;
        }

        foreach (var field in definition.Fields)
        {
            var fieldSchema = GetJsonSchema(
                GetContentFieldType(field.FieldDefinition.Name, contentOptions),
                serializerOptions);
            RebaseLocalReferences(
                fieldSchema,
                $"/properties/{EscapeJsonPointerSegment(field.Name)}");
            properties[field.Name] = fieldSchema;
        }

        return schema;
    }

    private static JsonObject GetJsonSchema(Type type, JsonSerializerOptions serializerOptions)
    {
        var schema = serializerOptions.GetJsonSchemaAsNode(
            type,
            new JsonSchemaExporterOptions
            {
                TransformSchemaNode = static (context, node) =>
                {
                    if (context.PropertyInfo?.AttributeProvider is MemberInfo member &&
                        member.GetCustomAttribute<DescriptionAttribute>() is { } description)
                    {
                        var transformed = node as JsonObject ?? [];
                        transformed["description"] = description.Description;

                        return transformed;
                    }

                    return node;
                },
            });

        return schema as JsonObject ?? [];
    }

    private static void RebaseLocalReferences(JsonNode node, string prefix)
    {
        if (node is JsonObject jsonObject)
        {
            if (jsonObject["$ref"]?.GetValue<string>() is { } reference &&
                reference.StartsWith('#'))
            {
                jsonObject["$ref"] = $"#{prefix}{reference[1..]}";
            }

            foreach (var property in jsonObject)
            {
                if (property.Value is not null)
                {
                    RebaseLocalReferences(property.Value, prefix);
                }
            }
        }
        else if (node is JsonArray jsonArray)
        {
            foreach (var item in jsonArray)
            {
                if (item is not null)
                {
                    RebaseLocalReferences(item, prefix);
                }
            }
        }
    }

    private static string EscapeJsonPointerSegment(string value) =>
        value.Replace("~", "~0", StringComparison.Ordinal)
            .Replace("/", "~1", StringComparison.Ordinal);

    private static Type GetContentPartType(string name, ContentOptions contentOptions) =>
        contentOptions.ContentPartOptionsLookup.TryGetValue(name, out var option)
            ? option.Type
            : typeof(ContentPart);

    private static Type GetContentFieldType(string name, ContentOptions contentOptions) =>
        contentOptions.ContentFieldOptionsLookup.TryGetValue(name, out var option)
            ? option.Type
            : typeof(ContentField);

    private static void SetReadOnly(JsonObject properties, string name)
    {
        if (properties[name] is JsonObject property)
        {
            property["readOnly"] = true;
        }
    }

    private static string GetJsonPropertyName(string name, JsonSerializerOptions serializerOptions)
        => serializerOptions.GetTypeInfo<ContentItemSchema>().Properties
            .First(property => property.AttributeProvider is MemberInfo member && member.Name == name)
            .Name;

    internal sealed class ContentItemSchema
    {
        [Description("The stable identifier shared by every version of the content item.")]
        public string ContentItemId { get; set; }

        [Description("The identifier of this specific content item version.")]
        public string ContentItemVersionId { get; set; }

        [Description("The content type that defines the item's available parts and fields.")]
        public string ContentType { get; set; }

        [Description("The human-readable text used to identify the content item.")]
        public string DisplayText { get; set; }

        [Description("Whether this is the latest version of the content item.")]
        public bool Latest { get; set; }

        [Description("Whether this version is published.")]
        public bool Published { get; set; }

        [Description("The UTC date and time when this version was last modified.")]
        public DateTime? ModifiedUtc { get; set; }

        [Description("The UTC date and time when this version was published, or null when it is unpublished.")]
        public DateTime? PublishedUtc { get; set; }

        [Description("The UTC date and time when the content item was created.")]
        public DateTime? CreatedUtc { get; set; }

        [Description("The identifier of the user who owns the content item.")]
        public string Owner { get; set; }

        [Description("The user name of the person who last modified this version.")]
        public string Author { get; set; }
    }
}
