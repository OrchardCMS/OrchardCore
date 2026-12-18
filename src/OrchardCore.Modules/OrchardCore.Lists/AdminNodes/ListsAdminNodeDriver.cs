using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentTypes;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Lists.Models;
using OrchardCore.Localization.Data;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.Navigation;

namespace OrchardCore.Lists.AdminNodes;

public sealed class ListsAdminNodeDriver : DisplayDriver<MenuItem, ListsAdminNode>
{
    private readonly IContentDefinitionManager _contentDefinitionManager;
    private readonly IDataLocalizer D;

    internal readonly IStringLocalizer S;

    public ListsAdminNodeDriver(
        IContentDefinitionManager contentDefinitionManager,
        IStringLocalizer<ListsAdminNodeDriver> stringLocalizer,
        IDataLocalizer dataLocalizer)
    {
        _contentDefinitionManager = contentDefinitionManager;
        S = stringLocalizer;
        D = dataLocalizer;
    }

    public override Task<IDisplayResult> DisplayAsync(ListsAdminNode treeNode, BuildDisplayContext context)
    {
        return CombineAsync(
            View("ListsAdminNode_Fields_TreeSummary", treeNode).Location("TreeSummary", "Content"),
            View("ListsAdminNode_Fields_TreeThumbnail", treeNode).Location("TreeThumbnail", "Content")
        );
    }

    public override async Task<IDisplayResult> EditAsync(ListsAdminNode treeNode, BuildEditorContext context)
    {
        var contentTypes = await GetContentTypesSelectListAsync();

        return Initialize<ListsAdminNodeViewModel>("ListsAdminNode_Fields_TreeEdit", model =>
        {
            model.ContentType = treeNode.ContentType;
            model.ContentTypes = contentTypes;
            model.IconForContentItems = treeNode.IconForContentItems;
            model.AddContentTypeAsParent = treeNode.AddContentTypeAsParent;
            model.IconForParentLink = treeNode.IconForParentLink;
        }).Location(l => l.Zone("Content").Card(ListsLocalizationSources.Lists, "10"));
    }

    public override async Task<IDisplayResult> UpdateAsync(ListsAdminNode treeNode, UpdateEditorContext context)
    {
        var model = new ListsAdminNodeViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix,
            m => m.ContentType, x => x.IconForContentItems,
            m => m.AddContentTypeAsParent,
            m => m.IconForParentLink);

        if (string.IsNullOrEmpty(model.ContentType))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.ContentType), S["Content type field is required."]);
        }
        else if (!await IsValidContentTypeAsync(model.ContentType))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.ContentType), S["Invalid Content type provided."]);
        }

        treeNode.ContentType = model.ContentType;
        treeNode.IconForContentItems = model.IconForContentItems;
        treeNode.AddContentTypeAsParent = model.AddContentTypeAsParent;
        treeNode.IconForParentLink = model.IconForParentLink;

        return await EditAsync(treeNode, context);
    }

    private async Task<List<SelectListItem>> GetContentTypesSelectListAsync()
    {
        var contentTypeDefinitions = await _contentDefinitionManager.ListTypeDefinitionsAsync();

        return contentTypeDefinitions
            .Where(ctd => ctd.Parts.Any(p => p.PartDefinition.Name.Equals(nameof(ListPart), StringComparison.OrdinalIgnoreCase)))
            .OrderBy(ctd => ctd.DisplayName)
            .Select(ctd => new SelectListItem(D[ctd.DisplayName, DataLocalizationContext.ContentType], ctd.Name))
            .ToList();
    }

    private async Task<bool> IsValidContentTypeAsync(string contentType)
    {
        var definition = await _contentDefinitionManager.GetTypeDefinitionAsync(contentType);

        if (definition is null)
        {
            return false;
        }

        return definition.Parts.Any(p => p.PartDefinition.Name.Equals(nameof(ListPart), StringComparison.OrdinalIgnoreCase));
    }
}
