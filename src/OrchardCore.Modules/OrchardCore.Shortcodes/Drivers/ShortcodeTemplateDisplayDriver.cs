using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Localization;
using OrchardCore.Shortcodes.ViewModels;

namespace OrchardCore.Shortcodes.Drivers;

/// <summary>
/// Builds the editor of a shortcode template, whose fields are grouped in cards by their placement.
/// The cards placed in the "Content" zone are shown beside the preview of the shortcode, the ones placed in the "Footer" zone below it.
/// </summary>
internal sealed class ShortcodeTemplateDisplayDriver : DisplayDriver<ShortcodeTemplateViewModel>
{
    public override IDisplayResult Edit(ShortcodeTemplateViewModel model, BuildEditorContext context)
    {
        return Combine(
            View("ShortcodeTemplateGeneral_Edit", model)
                .Location(l => l.Zone("Content", "1").Card(CommonLocalizationSources.General, "10")),
            // The page creating a template describes its content differently.
            View(context.IsNew ? "ShortcodeTemplateCreateContent_Edit" : "ShortcodeTemplateContent_Edit", model)
                .Location(l => l.Zone("Footer", "1").Card(ShortcodesLocalizationSources.Template, "20")));
    }

    public override async Task<IDisplayResult> UpdateAsync(ShortcodeTemplateViewModel model, UpdateEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(model, Prefix,
            m => m.Name,
            m => m.Hint,
            m => m.Usage,
            m => m.SelectedCategories,
            m => m.DefaultValue,
            m => m.Content);

        return Edit(model, context);
    }

    // The fields keep the names the page posts, which the controller validates and the scripts of the page select.
    protected override void BuildPrefix(ShortcodeTemplateViewModel model, string htmlFieldPrefix)
    {
        Prefix = htmlFieldPrefix ?? string.Empty;
    }
}
