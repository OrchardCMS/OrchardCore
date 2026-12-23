using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Localization;
using OrchardCore.Media.ViewModels;

namespace OrchardCore.Media.Drivers;

/// <summary>
/// Builds the editor of a media profile, whose fields are grouped in cards by their placement.
/// </summary>
internal sealed class MediaProfileDisplayDriver : DisplayDriver<MediaProfileViewModel>
{
    public override IDisplayResult Edit(MediaProfileViewModel model, BuildEditorContext context)
    {
        // The pages creating and editing a media profile lay out their fields differently.
        var shapePrefix = context.IsNew ? "MediaProfileCreate" : "MediaProfile";

        return Combine(
            View($"{shapePrefix}General_Edit", model)
                .Location(l => l.Zone("Content", "1").Card(CommonLocalizationSources.General, "10")),
            View($"{shapePrefix}ImageProcessing_Edit", model)
                .Location(l => l.Zone("Content", "2").Card(MediaLocalizationSources.ImageProcessing, "20")));
    }

    public override async Task<IDisplayResult> UpdateAsync(MediaProfileViewModel model, UpdateEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(model, Prefix,
            m => m.Name,
            m => m.Hint,
            m => m.SelectedWidth,
            m => m.CustomWidth,
            m => m.SelectedHeight,
            m => m.CustomHeight,
            m => m.SelectedMode,
            m => m.SelectedFormat,
            m => m.Quality,
            m => m.BackgroundColor,
            m => m.AutoOrient);

        return Edit(model, context);
    }

    // The fields keep the names the page posts, which the controller validates and the scripts of the page select.
    protected override void BuildPrefix(MediaProfileViewModel model, string htmlFieldPrefix)
    {
        Prefix = htmlFieldPrefix ?? string.Empty;
    }
}
