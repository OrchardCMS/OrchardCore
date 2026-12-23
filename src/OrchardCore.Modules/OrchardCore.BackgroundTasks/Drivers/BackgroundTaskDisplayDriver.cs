using OrchardCore.BackgroundTasks.ViewModels;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Localization;

namespace OrchardCore.BackgroundTasks.Drivers;

/// <summary>
/// Builds the editor of the settings of a background task, whose fields are grouped in tabs and cards by their placement.
/// </summary>
internal sealed class BackgroundTaskDisplayDriver : DisplayDriver<BackgroundTaskViewModel>
{
    public override IDisplayResult Edit(BackgroundTaskViewModel model, BuildEditorContext context)
    {
        return Combine(
            View("BackgroundTaskGeneral_Edit", model)
                .Location(l => l.Zone("Content", "1").Tab(BackgroundTasksLocalizationSources.Properties, "10").Card(CommonLocalizationSources.General, "10")),
            View("BackgroundTaskLocking_Edit", model)
                .Location(l => l.Zone("Content", "2").Tab(BackgroundTasksLocalizationSources.Advanced, "20").Card(BackgroundTasksLocalizationSources.Locking, "10")));
    }

    public override async Task<IDisplayResult> UpdateAsync(BackgroundTaskViewModel model, UpdateEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(model, Prefix,
            m => m.Description,
            m => m.Schedule,
            m => m.UsePipeline,
            m => m.LockTimeout,
            m => m.LockExpiration);

        return Edit(model, context);
    }

    // The fields keep the names the page posts, which the controller validates and the scripts of the page select.
    protected override void BuildPrefix(BackgroundTaskViewModel model, string htmlFieldPrefix)
    {
        Prefix = htmlFieldPrefix ?? string.Empty;
    }
}
