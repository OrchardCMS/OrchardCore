using OrchardCore.ContentTypes.ViewModels;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Localization;

namespace OrchardCore.ContentTypes.Drivers;

/// <summary>
/// Builds the editor of a new content type, whose fields are grouped in cards by their placement.
/// </summary>
internal sealed class CreateTypeDisplayDriver : DisplayDriver<CreateTypeViewModel>
{
    public override IDisplayResult Edit(CreateTypeViewModel model, BuildEditorContext context)
    {
        return View("CreateTypeGeneral_Edit", model)
            .Location(l => l.Zone("Content", "1").Card(CommonLocalizationSources.General, "10"));
    }

    public override async Task<IDisplayResult> UpdateAsync(CreateTypeViewModel model, UpdateEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(model, Prefix, m => m.DisplayName, m => m.Name);

        return Edit(model, context);
    }

    // The fields keep the names the page posts, which the controller validates and the scripts of the page select.
    protected override void BuildPrefix(CreateTypeViewModel model, string htmlFieldPrefix)
    {
        Prefix = htmlFieldPrefix ?? string.Empty;
    }
}
