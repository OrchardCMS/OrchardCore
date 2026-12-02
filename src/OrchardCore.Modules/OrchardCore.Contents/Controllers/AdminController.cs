using OrchardCore.Localization;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Contents.Services;
using OrchardCore.Contents.ViewModels;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.Navigation;
using OrchardCore.Routing;
using OrchardCore.Security.Permissions;
using YesSql;
using YesSql.Filters.Query;
using YesSql.Services;

namespace OrchardCore.Contents.Controllers;

public sealed class AdminController : Controller, IUpdateModel
{
    private readonly IStringLocalizerFactory _localizerFactory;

    private readonly IAuthorizationService _authorizationService;
    private readonly IContentManager _contentManager;
    private readonly IContentItemDisplayManager _contentItemDisplayManager;
    private readonly IContentDefinitionManager _contentDefinitionManager;
    private readonly IDisplayManager<ContentOptionsViewModel> _contentOptionsDisplayManager;
    private readonly ISession _session;
    private readonly INotifier _notifier;

    internal readonly IHtmlLocalizer H;
    internal readonly IStringLocalizer S;

    public AdminController(
        IAuthorizationService authorizationService,
        IContentManager contentManager,
        IContentItemDisplayManager contentItemDisplayManager,
        IContentDefinitionManager contentDefinitionManager,
        IDisplayManager<ContentOptionsViewModel> contentOptionsDisplayManager,
        ISession session,
        INotifier notifier,
        IHtmlLocalizer<AdminController> htmlLocalizer,
        IStringLocalizer<AdminController> stringLocalizer,
        IStringLocalizerFactory localizerFactory)
    {
        _localizerFactory = localizerFactory;
        _authorizationService = authorizationService;
        _contentManager = contentManager;
        _contentItemDisplayManager = contentItemDisplayManager;
        _contentDefinitionManager = contentDefinitionManager;
        _contentOptionsDisplayManager = contentOptionsDisplayManager;
        _session = session;
        _notifier = notifier;

        H = htmlLocalizer;
        S = stringLocalizer;
    }

    [Admin("Contents/ContentItems/{contentTypeId?}", "ListContentItems")]
    public async Task<IActionResult> List(
        [FromServices] IOptions<PagerOptions> pagerOptions,
        [FromServices] IShapeFactory shapeFactory,
        [FromServices] IContentsAdminListQueryService contentsAdminListQueryService,
        [FromServices] IAdminListGroupingService groupingService,
        [ModelBinder(BinderType = typeof(ContentItemFilterEngineModelBinder), Name = "q")] QueryFilterResult<ContentItem> queryFilterResult,
        ContentOptionsViewModel options,
        PagerParameters pagerParameters,
        [ModelBinder(BinderType = typeof(CommaSeparatedStringArrayModelBinder))] string[] contentTypeId = null,
        [ModelBinder(BinderType = typeof(CommaSeparatedStringArrayModelBinder))] string[] stereotype = null)
    {
        var contentTypeDefinitions = (await _contentDefinitionManager.ListTypeDefinitionsAsync())
            .OrderBy(ctd => ctd.DisplayName)
            .ToArray();

        if (!await _authorizationService.AuthorizeContentTypeDefinitionsAsync(User, CommonPermissions.ListContent, contentTypeDefinitions, _contentManager))
        {
            return Forbid();
        }

        var contentTypeIds = contentTypeId is { Length: > 1 }
            ? contentTypeId.Distinct(StringComparer.Ordinal).ToArray()
            : contentTypeId;

        // The parameter contentTypeId is used by the AdminMenus. Pass it to the options.
        if (contentTypeIds is { Length: 1 })
        {
            options.SelectedContentType = contentTypeIds[0];
        }

        // The filter is bound separately and mapped to the options.
        // The options must still be bound so that options that are not filters are still bound.
        options.FilterResult = queryFilterResult;

        var hasSelectedContentType = !string.IsNullOrEmpty(options.SelectedContentType);
        var hasMultipleContentTypes = !hasSelectedContentType && contentTypeIds is { Length: > 1 };

        if (hasSelectedContentType)
        {
            // When the selected content type is provided via the route or options a placeholder node is used to apply a filter.
            options.FilterResult.TryAddOrReplace(new ContentTypeFilterNode(options.SelectedContentType));

            var contentTypeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(options.SelectedContentType);
            if (contentTypeDefinition == null)
            {
                return NotFound();
            }

            options.CreatableTypes = await GetCreatableTypeOptionsAsync(options.CanCreateSelectedContentType, contentTypeDefinition);
        }
        else if (hasMultipleContentTypes)
        {
            // When multiple content type IDs are provided, a placeholder node is used to apply a filter for all of them.
            options.FilterResult.TryAddOrReplace(new ContentTypeFilterNode(contentTypeIds));

            var typeDefinitions = contentTypeIds
                .Select(id => contentTypeDefinitions.FirstOrDefault(d => string.Equals(d.Name, id, StringComparison.Ordinal)))
                .Where(d => d != null)
                .ToArray();

            if (typeDefinitions.Length > 0)
            {
                options.ContentTypeOptions = await GetListableContentTypeOptionsAsync(typeDefinitions, options.SelectedContentType, false);
                options.CreatableTypes = await GetCreatableTypeOptionsAsync(false, typeDefinitions);
            }
        }

        var stereotypes = stereotype is { Length: > 1 }
            ? stereotype.Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
            : stereotype;

        if (!hasSelectedContentType && !hasMultipleContentTypes)
        {
            if (stereotypes is { Length: 1 })
            {
                var singleStereotype = stereotypes[0];

                // When a stereotype is provided via the query parameter or options a placeholder node is used to apply a filter.
                options.FilterResult.TryAddOrReplace(new StereotypeFilterNode(singleStereotype));

                var availableContentTypeDefinitions = contentTypeDefinitions
                    .Where(definition => definition.StereotypeEquals(singleStereotype, StringComparison.OrdinalIgnoreCase))
                    .ToArray();

                if (availableContentTypeDefinitions.Length > 0)
                {
                    options.ContentTypeOptions = await GetListableContentTypeOptionsAsync(availableContentTypeDefinitions, options.SelectedContentType, false);
                    options.CreatableTypes = await GetCreatableTypeOptionsAsync(options.CanCreateSelectedContentType, availableContentTypeDefinitions);
                }
            }
            else if (stereotypes is { Length: > 1 })
            {
                // When multiple stereotypes are provided, a placeholder node is used to apply a filter for all of them.
                options.FilterResult.TryAddOrReplace(new StereotypeFilterNode(stereotypes));

                var availableContentTypeDefinitions = contentTypeDefinitions
                    .Where(definition => stereotypes.Any(s => definition.StereotypeEquals(s, StringComparison.OrdinalIgnoreCase)))
                    .ToArray();

                if (availableContentTypeDefinitions.Length > 0)
                {
                    options.ContentTypeOptions = await GetListableContentTypeOptionsAsync(availableContentTypeDefinitions, options.SelectedContentType, false);
                    options.CreatableTypes = await GetCreatableTypeOptionsAsync(options.CanCreateSelectedContentType, availableContentTypeDefinitions);
                }
            }
        }

        if (options.CreatableTypes == null)
        {
            // At this point, the creatable types were not yet populated. Populate them using all creatable types.
            var creatableContentTypeDefinitions = contentTypeDefinitions
                .Where(ctd => ctd.IsCreatable())
                .ToArray();

            options.CreatableTypes = await GetCreatableTypeOptionsAsync(false, creatableContentTypeDefinitions);
        }

        // We populate the remaining SelectLists.
        options.ContentStatuses =
        [
            new SelectListItem(S["Latest"], nameof(ContentsStatus.Latest)),
            new SelectListItem(S["Published"], nameof(ContentsStatus.Published)),
            new SelectListItem(S["Unpublished"], nameof(ContentsStatus.Draft)),
            new SelectListItem(S["All versions"], nameof(ContentsStatus.AllVersions)),
        ];

        if (await IsAuthorizedAsync(CommonPermissions.ListContent))
        {
            options.ContentStatuses.Insert(1, new SelectListItem(S["Owned by me"], nameof(ContentsStatus.Owner)));
        }

        options.ContentSorts =
        [
            new SelectListItem(S["Recently created"], nameof(ContentsOrder.Created)),
            new SelectListItem(S["Recently modified"], nameof(ContentsOrder.Modified)),
            new SelectListItem(S["Recently published"], nameof(ContentsOrder.Published)),
            new SelectListItem(S["Title"], nameof(ContentsOrder.Title)),
        ];

        options.ContentsBulkAction =
        [
            new SelectListItem(S["Publish Now"], nameof(ContentsBulkAction.PublishNow)),
            new SelectListItem(S["Unpublish"], nameof(ContentsBulkAction.Unpublish)),
            new SelectListItem(_localizerFactory.Localize(CommonLocalizationSources.Delete), nameof(ContentsBulkAction.Remove)),
        ];

        if (options.ContentTypeOptions == null
            && (string.IsNullOrEmpty(options.SelectedContentType) || contentTypeIds is not { Length: > 0 }))
        {
            options.ContentTypeOptions = await GetListableContentTypeOptionsAsync(contentTypeDefinitions, options.SelectedContentType, true);
        }

        // If ContentTypeOptions is not initialized by query string or by the code above, initialize it.
        options.ContentTypeOptions ??= [];

        // With the populated options, filter the query allowing the filters to alter the options.
        var grouping = groupingService.GetSelection(ContentsAdminList.Name);
        var pager = new Pager(pagerParameters, pagerOptions.Value);
        var maxPagedCount = pagerOptions.Value.MaxPagedCount;
        IQuery<ContentItem> query = null;
        ContentsAdminListPage groupedPage = null;
        if (grouping.Provider != null)
        {
            if (grouping.Provider is not IContentsAdminListGroupingProvider provider)
            {
                throw new NotSupportedException("Content list grouping providers must support database-side pagination.");
            }

            groupedPage = await contentsAdminListQueryService.QueryGroupedAsync(options, this, provider,
                pager.GetStartIndex(), pager.PageSize, maxPagedCount, HttpContext.RequestAborted);
        }
        else
        {
            query = await contentsAdminListQueryService.QueryAsync(options, this);
        }

        // The search text is provided back to the UI.
        options.SearchText = options.FilterResult.ToString();
        options.OriginalSearchText = options.SearchText;

        // Populate route values to maintain previous route data when generating page links.
        options.RouteValues.TryAdd("q", options.FilterResult.ToString());

        options.RouteValues[AdminListGroupingSelection.QueryKey] = grouping.Name;
        int totalItemCount;
        IEnumerable<ContentItem> pageOfContentItems;
        IReadOnlyList<AdminListGroup> pageGroups = null;
        if (grouping.Provider != null)
        {
            totalItemCount = groupedPage.TotalCount;
            var page = groupedPage.Groups;
            var ids = page.SelectMany(group => group.Source.Cast<ContentItemIndex>()).Select(index => index.DocumentId).ToArray();
            var items = ids.Length == 0
                ? []
                : (await _session.Query<ContentItem, ContentItemIndex>(index => index.DocumentId.IsIn(ids)).ListAsync(_contentManager)).ToArray();
            var byId = items.ToDictionary(item => item.Id);
            pageGroups = page.Select(group => new AdminListGroup
            {
                Key = group.Key,
                Title = group.Title,
                TotalCount = group.TotalCount,
                Source = group.Source.Cast<ContentItemIndex>().Select(index => byId[index.DocumentId]).ToArray(),
            }).ToArray();
            pageOfContentItems = pageGroups.SelectMany(group => group.Source.Cast<ContentItem>()).ToArray();
        }
        else
        {
            totalItemCount = maxPagedCount > 0 ? maxPagedCount : await query.CountAsync();
            // Load items so that loading handlers are invoked.
            pageOfContentItems = await query.Skip(pager.GetStartIndex()).Take(pager.PageSize).ListAsync(_contentManager);
        }

        var contentItemsCount = pageOfContentItems.Count();

        // The items aren't counted when a maximum is set, but no item comes after a page that isn't full,
        // so that page tells where the list ends.
        if (grouping.Provider == null && maxPagedCount > 0 && contentItemsCount < pager.PageSize)
        {
            totalItemCount = Math.Min(pager.GetStartIndex() + contentItemsCount, maxPagedCount);
        }

        var pagerShape = await shapeFactory.PagerAsync(pager, totalItemCount, options.RouteValues);

        // Populate options pager summary values.
        var startIndex = (pager.Page - 1) * pager.PageSize + 1;
        options.StartIndex = startIndex;
        options.EndIndex = startIndex + contentItemsCount - 1;
        options.ContentItemsCount = contentItemsCount;
        options.TotalItemCount = totalItemCount;

        var header = await _contentOptionsDisplayManager.BuildEditorAsync(options, this, false, string.Empty, string.Empty);

        // The AdminList shape renders the items with the configured layout (List, Grid, ...).
        var list = new AdminListContext<ContentItem>
        {
            Source = pageOfContentItems,
            Groups = pageGroups,
            Header = header,
            Pager = pagerShape,
        };

        // What this listing is filtered by, so a column provider can decide on a column from it, e.g. add one
        // that only makes sense for a content type or a stereotype.
        if (contentTypeIds is { Length: > 0 })
        {
            list.Data[ContentsAdminList.ContentTypesKey] = contentTypeIds;
        }

        if (stereotypes is { Length: > 0 })
        {
            list.Data[ContentsAdminList.StereotypesKey] = stereotypes;
        }


        var shapeViewModel = await shapeFactory.CreateAsync<ListContentsViewModel>("ContentsAdminList", viewModel =>
        {
            viewModel.ContentItems = pageOfContentItems.ToList();
            viewModel.Pager = pagerShape;
            viewModel.Options = options;
            viewModel.Header = header;
            viewModel.List = list;
        });

        if (TempData.TryGetValue(nameof(ModelState), out var modelStateJson) && modelStateJson is string)
        {
            var errors = JsonSerializer.Deserialize<Dictionary<string, string[]>>((string)modelStateJson);
            if (errors is not null)
            {
                foreach (var error in errors)
                {
                    foreach (var errorMessage in error.Value)
                    {
                        ModelState.AddModelError(error.Key, errorMessage);
                    }
                }
            }
        }

        return View(shapeViewModel);
    }

    [HttpPost]
    [ActionName(nameof(List))]
    [FormValueRequired("submit.Filter")]
    public async Task<ActionResult> ListFilterPOST(ContentOptionsViewModel options)
    {
        var grouping = HttpContext.RequestServices.GetRequiredService<IAdminListGroupingService>().GetSelection(ContentsAdminList.Name);
        options.RouteValues[AdminListGroupingSelection.QueryKey] = grouping.Name;
        // When the user has typed something into the search input no further evaluation of the form post is required.
        if (!string.Equals(options.SearchText, options.OriginalSearchText, StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToAction(nameof(List), new RouteValueDictionary
            {
                { "q", options.SearchText },
                { AdminListGroupingSelection.QueryKey, grouping.Name },
            });
        }

        // Evaluate the values provided in the form post and map them to the filter result and route values.
        await _contentOptionsDisplayManager.UpdateEditorAsync(options, this, false, string.Empty, string.Empty);

        // The route value must always be added after the editors have updated the models.
        options.RouteValues.TryAdd("q", options.FilterResult.ToString());

        return RedirectToAction(nameof(List), options.RouteValues);
    }

    [HttpPost]
    [ActionName(nameof(List))]
    [FormValueRequired("submit.BulkAction")]
    public async Task<ActionResult> ListPOST(ContentOptionsViewModel options, long[] itemIds)
    {
        if (itemIds.Length > 0)
        {
            // Load items so that loading handlers are invoked.
            var checkedContentItems = await _session.Query<ContentItem, ContentItemIndex>()
                .Where(x => x.DocumentId.IsIn(itemIds) && x.Latest)
                .ListAsync(_contentManager);

            switch (options.BulkAction)
            {
                case ContentsBulkAction.None:
                    break;
                case ContentsBulkAction.PublishNow:
                    foreach (var item in checkedContentItems)
                    {
                        if (await _authorizationService.AuthorizeAsync(User, CommonPermissions.PublishContent, item) is var authorized
                            && !(authorized && await _contentManager.PublishAsync(item)))
                        {
                            await _notifier.WarningAsync(H["Couldn't publish selected content."]);
                            await _session.CancelAsync();

                            return authorized
                                ? RedirectToListActionWithModelState()
                                : Forbid();
                        }
                    }
                    await _notifier.SuccessAsync(H["Content published successfully."]);
                    break;
                case ContentsBulkAction.Unpublish:
                    foreach (var item in checkedContentItems)
                    {
                        if (await IsAuthorizedAsync(CommonPermissions.PublishContent, item) is var authorized
                            && !(authorized && await _contentManager.UnpublishAsync(item)))
                        {
                            await _notifier.WarningAsync(H["Couldn't unpublish selected content."]);
                            await _session.CancelAsync();

                            return authorized
                                ? RedirectToListActionWithModelState()
                                : Forbid();
                        }
                    }
                    await _notifier.SuccessAsync(H["Content unpublished successfully."]);
                    break;
                case ContentsBulkAction.Remove:
                    foreach (var item in checkedContentItems)
                    {
                        if (await IsAuthorizedAsync(CommonPermissions.DeleteContent, item) is var authorized
                            && !(authorized && await _contentManager.RemoveAsync(item)))
                        {
                            await _notifier.WarningAsync(H["Couldn't remove selected content."]);
                            await _session.CancelAsync();

                            return authorized
                               ? RedirectToAction(nameof(List))
                               : Forbid();
                        }
                    }
                    await _notifier.SuccessAsync(H["Content removed successfully."]);
                    break;
                default:
                    return BadRequest();
            }
        }
        return RedirectToAction(nameof(List));
    }

    [Admin("Contents/ContentTypes/{id}/Create", "CreateContentItem")]
    public async Task<IActionResult> Create(string id)
    {
        var contentItem = await _contentManager.NewAsync(id);

        if (!await _authorizationService.AuthorizeContentTypeAsync(User, CommonPermissions.EditContent, id, CurrentUserId()))
        {
            return Forbid();
        }

        var model = await _contentItemDisplayManager.BuildEditorAsync(contentItem, this, true);

        return View(model);
    }

    [HttpPost]
    [ActionName(nameof(Create))]
    [FormValueRequired("submit.Save")]
    public Task<IActionResult> CreatePOST(
        string id,
        [Bind(Prefix = "submit.Save")] string submitSave,
        string returnUrl)
    {
        var stayOnSamePage = submitSave == "submit.SaveAndContinue";
        return CreateInternalAsync(id, returnUrl, stayOnSamePage, async contentItem =>
        {
            await _contentManager.SaveDraftAsync(contentItem);

            var typeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(contentItem.ContentType);

            await _notifier.SuccessAsync(string.IsNullOrWhiteSpace(typeDefinition?.DisplayName)
                ? H["Your content draft has been saved."]
                : H["Your {0} draft has been saved.", typeDefinition.DisplayName]);

            return true;
        });
    }

    [HttpPost]
    [ActionName(nameof(Create))]
    [FormValueRequired("submit.Publish")]
    public async Task<IActionResult> CreateAndPublishPOST(
        string id,
        [Bind(Prefix = "submit.Publish")] string submitPublish,
        string returnUrl)
    {
        if (string.IsNullOrEmpty(id))
        {
            return NotFound();
        }

        var stayOnSamePage = submitPublish == "submit.PublishAndContinue";
        // Pass a dummy content item to the authorization check to check for "own" variations permissions.
        if (!await _authorizationService.AuthorizeContentTypeAsync(User, CommonPermissions.PublishContent, id, CurrentUserId()))
        {
            return Forbid();
        }

        return await CreateInternalAsync(id, returnUrl, stayOnSamePage, async contentItem =>
        {
            if (await _contentManager.PublishAsync(contentItem))
            {
                var typeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(contentItem.ContentType);

                await _notifier.SuccessAsync(string.IsNullOrWhiteSpace(typeDefinition.DisplayName)
                    ? H["Your content has been published."]
                    : H["Your {0} has been published.", typeDefinition.DisplayName]);

                return true;
            }

            return false;
        });
    }

    [Admin("Contents/ContentItems/{contentItemId}/Display", "AdminContentItem")]
    public async Task<IActionResult> Display(string contentItemId)
    {
        var contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Latest);

        if (contentItem == null)
        {
            return NotFound();
        }

        if (!await IsAuthorizedAsync(CommonPermissions.ViewContent, contentItem))
        {
            return Forbid();
        }

        var model = await _contentItemDisplayManager.BuildDisplayAsync(contentItem, this, "DetailAdmin");

        return View(model);
    }

    [Admin("Contents/ContentItems/{contentItemId}/Edit", "EditContentItem")]
    public async Task<IActionResult> Edit(string contentItemId)
    {
        var contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Latest);

        if (contentItem == null)
        {
            return NotFound();
        }

        if (!await IsAuthorizedAsync(CommonPermissions.EditContent, contentItem))
        {
            return Forbid();
        }

        var model = await _contentItemDisplayManager.BuildEditorAsync(contentItem, this, false);

        return View(model);
    }

    [HttpPost]
    [ActionName(nameof(Edit))]
    [FormValueRequired("submit.Save")]
    public Task<IActionResult> EditPOST(
        string contentItemId,
        [Bind(Prefix = "submit.Save")] string submitSave,
        string returnUrl)
    {
        var stayOnSamePage = submitSave == "submit.SaveAndContinue";
        return EditInternalAsync(contentItemId, returnUrl, stayOnSamePage, async contentItem =>
        {
            await _contentManager.SaveDraftAsync(contentItem);

            var typeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(contentItem.ContentType);

            await _notifier.SuccessAsync(string.IsNullOrWhiteSpace(typeDefinition?.DisplayName)
                ? H["Your content draft has been saved."]
                : H["Your {0} draft has been saved.", typeDefinition.DisplayName]);

            return true;
        });
    }

    [HttpPost]
    [ActionName(nameof(Edit))]
    [FormValueRequired("submit.Publish")]
    public async Task<IActionResult> EditAndPublishPOST(
        string contentItemId,
        [Bind(Prefix = "submit.Publish")] string submitPublish,
        string returnUrl) => await PublishOrUnpublishAsync(submitPublish == "submit.PublishAndContinue", contentItemId, returnUrl, publish: true);

    [HttpPost]
    [ActionName(nameof(Edit))]
    [FormValueRequired("submit.Unpublish")]
    public async Task<IActionResult> EditAndUnpublishPOST(
    string contentItemId,
    [Bind(Prefix = "submit.Unpublish")] string submitUnpublish,
    string returnUrl) => await PublishOrUnpublishAsync(submitUnpublish == "submit.UnpublishAndContinue", contentItemId, returnUrl, publish: false);

    [HttpPost]
    public async Task<IActionResult> Delete(string contentItemId, string returnUrl)
    {
        var contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Latest);

        if (contentItem == null)
        {
            return NotFound();
        }

        if (!await IsAuthorizedAsync(CommonPermissions.DeleteContent, contentItem))
        {
            return Forbid();
        }

        var removed = await _contentManager.RemoveAsync(contentItem);
        if (removed)
        {
            await _notifier.SuccessAsync(H["Your content has been deleted."]);
        }
        else if (Url.IsLocalUrl(returnUrl))
        {
            await _notifier.ErrorAsync(H["The operation was canceled."]);
        }

        return Url.IsLocalUrl(returnUrl)
            ? this.LocalRedirect(returnUrl, true)
            : RedirectToAction(nameof(List));
    }

    [HttpPost]
    [Admin("Contents/ContentItems/{contentItemId}/Clone", "AdminCloneContentItem")]
    public async Task<IActionResult> Clone(string contentItemId, string returnUrl)
    {
        var contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Latest);

        if (contentItem == null)
        {
            return NotFound();
        }

        if (!await IsAuthorizedAsync(CommonPermissions.CloneContent, contentItem))
        {
            return Forbid();
        }

        try
        {
            await _contentManager.CloneAsync(contentItem);
        }
        catch (InvalidOperationException)
        {
            await _notifier.WarningAsync(H["Could not clone the content item."]);
            return Url.IsLocalUrl(returnUrl)
                ? this.LocalRedirect(returnUrl, true)
                : RedirectToAction(nameof(List));
        }

        await _notifier.InformationAsync(H["Successfully cloned. The clone was saved as a draft."]);

        return Url.IsLocalUrl(returnUrl)
            ? this.LocalRedirect(returnUrl, true)
            : RedirectToAction(nameof(List));
    }

    [HttpPost]
    [Admin("Contents/ContentItems/{contentItemId}/DiscardDraft", "AdminDiscardDraftContentItem")]
    public async Task<IActionResult> DiscardDraft(string contentItemId, string returnUrl)
    {
        var contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Latest);

        if (contentItem == null || contentItem.Published)
        {
            return NotFound();
        }

        if (!await IsAuthorizedAsync(CommonPermissions.DeleteContent, contentItem))
        {
            return Forbid();
        }

        await _contentManager.DiscardDraftAsync(contentItem);

        var typeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(contentItem.ContentType);

        await _notifier.SuccessAsync(string.IsNullOrWhiteSpace(typeDefinition?.DisplayName)
            ? H["The draft has been removed."]
            : H["The {0} draft has been removed.", typeDefinition.DisplayName]);

        return Url.IsLocalUrl(returnUrl)
            ? this.LocalRedirect(returnUrl, true)
            : RedirectToAction(nameof(List));
    }

    [HttpPost]
    [Admin("Contents/ContentItems/{contentItemId}/Delete", "AdminDeleteContentItem")]
    public async Task<IActionResult> Remove(string contentItemId, string returnUrl)
    {
        var contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Latest);

        if (!await IsAuthorizedAsync(CommonPermissions.DeleteContent, contentItem))
        {
            return Forbid();
        }

        if (contentItem != null)
        {
            var removed = await _contentManager.RemoveAsync(contentItem);
            if (removed)
            {
                var typeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(contentItem.ContentType);

                await _notifier.SuccessAsync(string.IsNullOrWhiteSpace(typeDefinition?.DisplayName)
                    ? H["That content has been removed."]
                    : H["That {0} has been removed.", typeDefinition.DisplayName]);
            }
            else if (Url.IsLocalUrl(returnUrl))
            {
                await _notifier.ErrorAsync(H["The operation was canceled."]);
            }
        }

        return Url.IsLocalUrl(returnUrl)
            ? this.LocalRedirect(returnUrl, true)
            : RedirectToAction(nameof(List));
    }

    [HttpPost]
    [Admin("Contents/ContentItems/{contentItemId}/Publish", "AdminPublishContentItem")]
    public async Task<IActionResult> Publish(string contentItemId, string returnUrl)
    {
        var contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Latest);
        if (contentItem == null)
        {
            return NotFound();
        }

        if (!await IsAuthorizedAsync(CommonPermissions.PublishContent, contentItem))
        {
            return Forbid();
        }

        var published = await _contentManager.PublishAsync(contentItem);

        var typeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(contentItem.ContentType);

        if (published)
        {

            if (string.IsNullOrEmpty(typeDefinition?.DisplayName))
            {
                await _notifier.SuccessAsync(H["That content has been published."]);
            }
            else
            {
                await _notifier.SuccessAsync(H["That {0} has been published.", typeDefinition.DisplayName]);
            }
        }
        else if (Url.IsLocalUrl(returnUrl))
        {
            await _notifier.ErrorAsync(H["The operation was canceled."]);
        }

        return Url.IsLocalUrl(returnUrl)
            ? this.LocalRedirect(returnUrl, true)
            : RedirectToListActionWithModelState();
    }

    [HttpPost]
    [Admin("Contents/ContentItems/{contentItemId}/Unpublish", "AdminUnpublishContentItem")]
    public async Task<IActionResult> Unpublish(string contentItemId, string returnUrl)
    {
        var contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Latest);
        if (contentItem == null)
        {
            return NotFound();
        }

        if (!await IsAuthorizedAsync(CommonPermissions.PublishContent, contentItem))
        {
            return Forbid();
        }

        var unpublished = await _contentManager.UnpublishAsync(contentItem);

        var typeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(contentItem.ContentType);

        if (unpublished)
        {
            if (string.IsNullOrEmpty(typeDefinition?.DisplayName))
            {
                await _notifier.SuccessAsync(H["The content has been unpublished."]);
            }
            else
            {
                await _notifier.SuccessAsync(H["The {0} has been unpublished.", typeDefinition.DisplayName]);
            }
        }
        else if (Url.IsLocalUrl(returnUrl))
        {
            await _notifier.ErrorAsync(H["The operation was canceled."]);
        }

        return Url.IsLocalUrl(returnUrl)
            ? this.LocalRedirect(returnUrl, true)
            : RedirectToListActionWithModelState();
    }

    private async Task<IActionResult> CreateInternalAsync(
        string id,
        string returnUrl,
        bool stayOnSamePage,
        Func<ContentItem, Task<bool>> conditionallyPublish)
    {
        var contentItem = await _contentManager.NewAsync(id);

        if (!await IsAuthorizedAsync(CommonPermissions.EditContent, contentItem))
        {
            return Forbid();
        }

        var model = await _contentItemDisplayManager.UpdateEditorAsync(contentItem, this, true);

        if (ModelState.IsValid)
        {
            await _contentManager.CreateAsync(contentItem, VersionOptions.Draft);
        }

        if (!ModelState.IsValid || !await conditionallyPublish(contentItem))
        {
            await _session.CancelAsync();
            return View(model);
        }

        if (!string.IsNullOrEmpty(returnUrl) && !stayOnSamePage)
        {
            return this.LocalRedirect(returnUrl, true);
        }

        var adminRouteValues = (await _contentManager.PopulateAspectAsync<ContentItemMetadata>(contentItem)).AdminRouteValues;

        if (!string.IsNullOrEmpty(returnUrl))
        {
            adminRouteValues.Add("returnUrl", returnUrl);
        }

        return RedirectToRoute(adminRouteValues);
    }

    private async Task<IActionResult> EditInternalAsync(
        string contentItemId,
        string returnUrl,
        bool stayOnSamePage,
        Func<ContentItem, Task<bool>> conditionallyPublish)
    {
        var contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.DraftRequired);

        if (contentItem == null)
        {
            return NotFound();
        }

        if (!await IsAuthorizedAsync(CommonPermissions.EditContent, contentItem))
        {
            return Forbid();
        }

        var model = await _contentItemDisplayManager.UpdateEditorAsync(contentItem, this, false);

        if (ModelState.IsValid)
        {
            await _contentManager.UpdateAsync(contentItem);
        }

        if (!ModelState.IsValid || !(await conditionallyPublish(contentItem)))
        {
            await _session.CancelAsync();
            return View(nameof(Edit), model);
        }

        if (returnUrl == null)
        {
            return RedirectToAction(nameof(Edit), new RouteValueDictionary
            {
                { "ContentItemId", contentItem.ContentItemId },
            });
        }

        if (stayOnSamePage)
        {
            return RedirectToAction(nameof(Edit), new RouteValueDictionary
            {
                { "ContentItemId", contentItem.ContentItemId },
                { "returnUrl", returnUrl },
            });
        }

        return this.LocalRedirect(returnUrl, true);
    }

    private async Task<List<SelectListItem>> GetCreatableTypeOptionsAsync(
        bool canCreateSelectedContentType,
        params ContentTypeDefinition[] contentTypeDefinitions)
    {
        var options = new List<SelectListItem>();

        var userId = CurrentUserId();

        // Always sort the content types by their display name to make UX selection easier.
        foreach (var contentTypeDefinition in contentTypeDefinitions.OrderBy(x => x.DisplayName))
        {
            // Allows non creatable types to be created by another admin page.
            var creatable = contentTypeDefinition.IsCreatable() || canCreateSelectedContentType;

            if (creatable && await _authorizationService.AuthorizeContentTypeAsync(User, CommonPermissions.EditContent, contentTypeDefinition, userId))
            {
                // Populate the creatable types.
                options.Add(new SelectListItem(contentTypeDefinition.DisplayName, contentTypeDefinition.Name));
            }
        }

        return options;
    }

    private async Task<List<SelectListItem>> GetListableContentTypeOptionsAsync(
        IEnumerable<ContentTypeDefinition> definitions,
        string selectedContentType,
        bool showSelectAll = true)
    {
        var currentUserId = CurrentUserId();

        var items = new List<SelectListItem>();

        if (showSelectAll)
        {
            items.Add(new SelectListItem(S["All content types"], string.Empty));
        }

        foreach (var definition in definitions)
        {
            if (!definition.IsListable()
                || !await _authorizationService.AuthorizeContentTypeAsync(User, CommonPermissions.ListContent, definition.Name, currentUserId))
            {
                continue;
            }

            items.Add(new SelectListItem(definition.DisplayName, definition.Name, string.Equals(definition.Name, selectedContentType, StringComparison.Ordinal)));
        }

        return items;
    }

    private string _currentUserId;

    private string CurrentUserId()
        => _currentUserId ??= User.FindFirstValue(ClaimTypes.NameIdentifier);

    private async Task<bool> IsAuthorizedAsync(Permission permission)
        => await _authorizationService.AuthorizeAsync(User, permission);

    private async Task<bool> IsAuthorizedAsync(Permission permission, object resource)
        => await _authorizationService.AuthorizeAsync(User, permission, resource);

    private RedirectToActionResult RedirectToListActionWithModelState()
    {
        var errors = ModelState
            .Where(ms => ms.Value.Errors.Count > 0)
            .ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value.Errors.Select(e => e.ErrorMessage).ToArray()
            );

        TempData[nameof(ModelState)] = JsonSerializer.Serialize(errors);

        return RedirectToAction(nameof(List));
    }

    private async Task<IActionResult> PublishOrUnpublishAsync(bool stayOnSamePage, string contentItemId, string returnUrl, bool publish)
    {
        var content = await _contentManager.GetAsync(contentItemId, VersionOptions.Latest);

        if (content == null)
        {
            return NotFound();
        }

        if (!await IsAuthorizedAsync(CommonPermissions.PublishContent, content))
        {
            return Forbid();
        }

        return await EditInternalAsync(contentItemId, returnUrl, stayOnSamePage, async contentItem =>
        {
            var hasBeenPublishedOrUnpublished = publish
                ? await _contentManager.PublishAsync(contentItem)
                : await _contentManager.UnpublishAsync(contentItem);

            if (hasBeenPublishedOrUnpublished)
            {
                var typeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(contentItem.ContentType);

                if (publish)
                {
                    await _notifier.SuccessAsync(
                        string.IsNullOrWhiteSpace(typeDefinition?.DisplayName)
                            ? H["Your content has been published."]
                            : H["Your {0} has been published.", typeDefinition.DisplayName]);
                }
                else
                {
                    await _notifier.SuccessAsync(
                        string.IsNullOrWhiteSpace(typeDefinition?.DisplayName)
                            ? H["Your content has been unpublished."]
                            : H["Your {0} has been unpublished.", typeDefinition.DisplayName]);
                }
            }

            return hasBeenPublishedOrUnpublished;
        });
    }
}
