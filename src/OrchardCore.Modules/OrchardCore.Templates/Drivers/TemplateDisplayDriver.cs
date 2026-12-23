using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Localization;
using OrchardCore.Templates.ViewModels;

namespace OrchardCore.Templates.Drivers;

/// <summary>
/// Builds the editor of a template, whose fields are grouped in cards by their placement.
/// </summary>
internal sealed class TemplateDisplayDriver : DisplayDriver<TemplateViewModel>
{
    public override IDisplayResult Edit(TemplateViewModel model, BuildEditorContext context)
    {
        return Combine(
            View("TemplateGeneral_Edit", model)
                .Location(l => l.Zone("Content", "1").Card(CommonLocalizationSources.General, "10")),
            View("TemplateContent_Edit", model)
                .Location(l => l.Zone("Content", "2").Card(TemplatesLocalizationSources.Template, "20")));
    }

    public override async Task<IDisplayResult> UpdateAsync(TemplateViewModel model, UpdateEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(model, Prefix, m => m.Name, m => m.Description, m => m.Content);

        return Edit(model, context);
    }

    // The fields keep the names the page posts, which the controller validates and the scripts of the page select.
    protected override void BuildPrefix(TemplateViewModel model, string htmlFieldPrefix)
    {
        Prefix = htmlFieldPrefix ?? string.Empty;
    }
}
