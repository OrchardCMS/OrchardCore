using OrchardCore.ContentTypes.ViewModels;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;

namespace OrchardCore.ContentTypes.Drivers;

/// <summary>
/// Builds the editor of the parts added to a content type, grouped in cards by their placement.
/// </summary>
internal sealed class AddPartsDisplayDriver : DisplayDriver<AddPartsViewModel>
{
    public override IDisplayResult Edit(AddPartsViewModel model, BuildEditorContext context)
    {
        return View("AddPartsSelection_Edit", model)
            .Location(l => l.Zone("Content", "1").Card(ContentTypesLocalizationSources.Parts, "10"));
    }

    public override async Task<IDisplayResult> UpdateAsync(AddPartsViewModel model, UpdateEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(model, Prefix, m => m.PartSelections);

        return Edit(model, context);
    }

    // The fields keep the names the page posts, which the controller binds and the scripts of the page select.
    protected override void BuildPrefix(AddPartsViewModel model, string htmlFieldPrefix)
    {
        Prefix = htmlFieldPrefix ?? string.Empty;
    }
}
