using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrchardCore.Admin;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.Contents;
using OrchardCore.ContentTypes.ViewModels;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.Flows.Models;
using OrchardCore.Flows.ViewModels;

namespace OrchardCore.Flows.Controllers;

[Admin("Flows/{action}", "Flows.{action}")]
public sealed class AdminController : Controller
{
    private readonly IContentManager _contentManager;
    private readonly IContentDefinitionManager _contentDefinitionManager;
    private readonly IUpdateModelAccessor _updateModelAccessor;
    private readonly IAuthorizationService _authorizationService;

    public AdminController(
        IContentManager contentManager,
        IContentDefinitionManager contentDefinitionManager,
        IUpdateModelAccessor updateModelAccessor,
        IAuthorizationService authorizationService)
    {
        _contentManager = contentManager;
        _contentDefinitionManager = contentDefinitionManager;
        _updateModelAccessor = updateModelAccessor;
        _authorizationService = authorizationService;
    }

    public async Task<IActionResult> BuildEditor(string id, string prefix, string prefixesName, string contentTypesName, string contentItemsName, string targetId, bool flowMetadata, string parentContentType, string partName, string cardCollectionType = null)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return NotFound();
        }

        var contentItem = await _contentManager.NewAsync(id);

        if (!await _authorizationService.AuthorizeAsync(User, CommonPermissions.EditContent, contentItem))
        {
            return Forbid();
        }

        // Does this editor need the flow metadata editor?
        var colSize = 12;
        IEnumerable<ContentTypeDefinition> containedContentTypes = null;

        if (flowMetadata)
        {
            var settings = (await _contentDefinitionManager.GetTypeDefinitionAsync(parentContentType))?.Parts.SingleOrDefault(x => x.Name == partName)?.GetSettings<FlowPartSettings>();
            var metadata = new FlowMetadata();
            contentItem.Weld(metadata);
            colSize = (int)Math.Round(metadata.Size / 100.0 * 12);
            containedContentTypes = await GetContainedContentTypesAsync(settings);
            metadata.Alignment = GetDefaultAlignment(settings);

            // Use provided cardCollectionType or default to FlowPart
            cardCollectionType ??= nameof(FlowPart);
        }
        else
        {
            cardCollectionType ??= nameof(BagPart);
        }

        // Create a Card Shape
        var contentCard = new Shape("ContentCard", new ContentCardViewModel
        {
            Updater = _updateModelAccessor.ModelUpdater,
            CollectionShapeType = cardCollectionType,
            ContentItem = contentItem,
            BuildEditor = true,
            // The card is requested when the item is added.
            IsNew = true,
            ParentContentType = parentContentType,
            CollectionPartName = partName,
            ContainedContentTypes = containedContentTypes,
            // Card Specific Properties
            TargetId = targetId,
            Inline = true,
            CanMove = true,
            CanDelete = true,
            // Input hidden
            // Prefixes
            PrefixValue = prefix,
            PrefixesName = prefixesName,
            // ContentTypes
            ContentTypesName = contentTypesName,
            // ContentItems
            ContentItemsName = contentItemsName,
            // Only parts with a flow metadata have columns.
            ColumnSize = flowMetadata ? colSize : null,
        });

        var model = new BuildEditorViewModel
        {
            EditorShape = contentCard,
        };
        return View("Display", model);
    }

    private async Task<IEnumerable<ContentTypeDefinition>> GetContainedContentTypesAsync(FlowPartSettings settings)
    {
        if (settings?.ContainedContentTypes == null || settings.ContainedContentTypes.Length == 0)
        {
            return await _contentDefinitionManager.ListWidgetTypeDefinitionsAsync();
        }

        var definitions = new List<ContentTypeDefinition>();

        foreach (var ct in settings.ContainedContentTypes)
        {
            var definition = await _contentDefinitionManager.GetTypeDefinitionAsync(ct);

            if (definition == null || !definition.StereotypeEquals("Widget"))
            {
                continue;
            }

            definitions.Add(definition);
        }

        return definitions;
    }
    private static FlowAlignment GetDefaultAlignment(FlowPartSettings settings)
    {

        if (settings?.DefaultAlignment == null)
        {
            return FlowAlignment.Justify;
        }

        return settings.DefaultAlignment.Value;
    }
}
