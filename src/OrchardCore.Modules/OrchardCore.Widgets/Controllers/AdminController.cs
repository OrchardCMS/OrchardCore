using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrchardCore.Admin;
using OrchardCore.ContentManagement;
using OrchardCore.Contents;
using OrchardCore.ContentTypes.ViewModels;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.Widgets.Models;
using OrchardCore.Widgets.ViewModels;

namespace OrchardCore.Widgets.Controllers;

[Admin("Widgets/{action}/{id?}", "Widgets.{action}")]
public sealed class AdminController : Controller
{
    private readonly IContentManager _contentManager;
    private readonly IUpdateModelAccessor _updateModelAccessor;
    private readonly IAuthorizationService _authorizationService;

    public AdminController(
        IContentManager contentManager,
        IUpdateModelAccessor updateModelAccessor,
        IAuthorizationService authorizationService)
    {
        _contentManager = contentManager;
        _updateModelAccessor = updateModelAccessor;
        _authorizationService = authorizationService;
    }

    public async Task<IActionResult> BuildEditor(string id, string prefix, string prefixesName, string contentTypesName, string contentItemsName, string zonesName, string zone, string targetId, string parentContentType, string partName)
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

        contentItem.Weld(new WidgetMetadata());

        var cardCollectionType = nameof(WidgetsListPart);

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
            // WidgetListPart Specific
            ZoneValue = zone,
            // Card Specific Properties
            TargetId = targetId,
            Inline = true,
            CanMove = true,
            CanDelete = true,
            // Input hidden
            // Prefixes
            PrefixValue = prefix,
            PrefixesId = prefixesName.Replace('.', '_'),
            PrefixesName = prefixesName,
            // ContentTypes
            ContentTypesId = contentTypesName.Replace('.', '_'),
            ContentTypesName = contentTypesName,
            // ContentItems
            ContentItemsId = contentItemsName.Replace('.', '_'),
            ContentItemsName = contentItemsName,
            // Zones
            ZonesId = zonesName.Replace('.', '_'),
            ZonesName = zonesName,
        });

        var model = new BuildEditorViewModel
        {
            EditorShape = contentCard,
        };

        return View("Display", model);
    }
}
