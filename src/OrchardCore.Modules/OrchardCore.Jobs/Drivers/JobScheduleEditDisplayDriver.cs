using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Jobs.ViewModels;

namespace OrchardCore.Jobs.Drivers;

/// <summary>
/// Builds the editor of a schedule, whose fields are grouped in cards by their placement.
/// </summary>
internal sealed class JobScheduleEditDisplayDriver : DisplayDriver<JobScheduleEditViewModel>
{
    public override IDisplayResult Edit(JobScheduleEditViewModel model, BuildEditorContext context)
    {
        return Combine(
            Initialize<JobScheduleEditViewModel>("JobScheduleJob_Edit", m => Populate(model, m))
                .Location(l => l.Zone("Content", "1").Card(JobsLocalizationSources.Job, "10")),
            Initialize<JobScheduleEditViewModel>("JobScheduleOccurrences_Edit", m => Populate(model, m))
                .Location(l => l.Zone("Content", "2").Card(JobsLocalizationSources.Schedule, "20")));
    }

    public override async Task<IDisplayResult> UpdateAsync(JobScheduleEditViewModel model, UpdateEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(model, Prefix, m => m.Name, m => m.Parameters, m => m.Cron, m => m.TimeZoneId, m => m.IsEnabled);

        // The job of a schedule doesn't change.
        if (model.IsNew)
        {
            await context.Updater.TryUpdateModelAsync(model, Prefix, m => m.JobName);
        }

        return Edit(model, context);
    }

    // The fields keep the names the page posts, which the controller validates and the cron expression editor selects.
    protected override void BuildPrefix(JobScheduleEditViewModel model, string htmlFieldPrefix)
    {
        Prefix = htmlFieldPrefix ?? string.Empty;
    }

    private static void Populate(JobScheduleEditViewModel source, JobScheduleEditViewModel model)
    {
        model.ScheduleId = source.ScheduleId;
        model.JobName = source.JobName;
        model.Name = source.Name;
        model.Cron = source.Cron;
        model.TimeZoneId = source.TimeZoneId;
        model.IsEnabled = source.IsEnabled;
        model.Parameters = source.Parameters;
        model.IsNew = source.IsNew;
        model.IsDeclared = source.IsDeclared;
        model.DefaultCron = source.DefaultCron;
        model.TimeZones = source.TimeZones;
        model.Jobs = source.Jobs;
    }
}
