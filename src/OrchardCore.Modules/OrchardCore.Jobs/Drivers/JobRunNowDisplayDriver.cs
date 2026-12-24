using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Jobs.ViewModels;

namespace OrchardCore.Jobs.Drivers;

/// <summary>
/// Builds the editor of a run queued with parameters, whose fields are grouped in cards by their placement.
/// </summary>
internal sealed class JobRunNowDisplayDriver : DisplayDriver<JobRunNowViewModel>
{
    public override IDisplayResult Edit(JobRunNowViewModel model, BuildEditorContext context)
    {
        return Initialize<JobRunNowViewModel>("JobRunNowGeneral_Edit", m => Populate(model, m))
            .Location(l => l.Zone("Content", "1").Card(JobsLocalizationSources.Run, "10"));
    }

    public override async Task<IDisplayResult> UpdateAsync(JobRunNowViewModel model, UpdateEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(model, Prefix, m => m.Title, m => m.Parameters);

        return Edit(model, context);
    }

    // The fields keep the names the page posts, which the controller validates.
    protected override void BuildPrefix(JobRunNowViewModel model, string htmlFieldPrefix)
    {
        Prefix = htmlFieldPrefix ?? string.Empty;
    }

    private static void Populate(JobRunNowViewModel source, JobRunNowViewModel model)
    {
        model.Name = source.Name;
        model.JobTitle = source.JobTitle;
        model.JobDescription = source.JobDescription;
        model.Title = source.Title;
        model.Parameters = source.Parameters;
    }
}
