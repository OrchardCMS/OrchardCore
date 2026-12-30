using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Jobs.Indexes;
using OrchardCore.Jobs.Models;
using OrchardCore.Jobs.Services;
using OrchardCore.Jobs.ViewModels;
using YesSql;
using YesSql.Services;
using ISession = YesSql.ISession;

namespace OrchardCore.Jobs.Drivers;

/// <summary>
/// Builds the row of the schedules admin list. Each shape is placed in a zone of the row for the List layout, and
/// in the zone of a column of <c>JobSchedules</c> for the Grid layout.
/// </summary>
internal sealed class JobScheduleDisplayDriver : DisplayDriver<JobSchedule>
{
    private const int RunsBatchSize = 500;

    private readonly ISession _session;
    private readonly JobDisplayService _displayService;
    private readonly IAuthorizationService _authorizationService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private bool? _canManage;
    private HashSet<string> _lastRunIds;

    public JobScheduleDisplayDriver(
        ISession session,
        JobDisplayService displayService,
        IAuthorizationService authorizationService,
        IHttpContextAccessor httpContextAccessor)
    {
        _session = session;
        _displayService = displayService;
        _authorizationService = authorizationService;
        _httpContextAccessor = httpContextAccessor;
    }

    public override async Task<IDisplayResult> DisplayAsync(JobSchedule schedule, BuildDisplayContext context)
    {
        _canManage ??= await _authorizationService.AuthorizeAsync(_httpContextAccessor.HttpContext?.User, JobsPermissions.ManageJobs);
        _lastRunIds ??= await GetLastRunIdsAsync();

        var job = _displayService.Find(schedule.JobName);

        // The job of the schedule may ask for a permission of its own.
        var canManage = _canManage.Value && await _authorizationService.CanManageJobAsync(_httpContextAccessor.HttpContext?.User, job);

        void Populate(JobScheduleRowViewModel model)
        {
            model.Schedule = schedule;
            model.JobTitle = _displayService.GetTitle(schedule.JobName);
            model.IsJobRegistered = job is not null;
            model.CanManage = canManage;

            // The schedule a registered job declares would be created again.
            model.CanDelete = !(schedule.IsDeclared && job?.Schedule is not null);
            model.HasLastRun = !string.IsNullOrEmpty(schedule.LastRunId) && _lastRunIds.Contains(schedule.LastRunId);
        }

        var results = new List<IDisplayResult>
        {
            Initialize<JobScheduleRowViewModel>("JobSchedule_Fields_SummaryAdmin", Populate)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Content:1")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Name:1"),
            Initialize<JobScheduleRowViewModel>("JobSchedule_Cron_SummaryAdmin", Populate)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Tags:10")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Schedule:5"),
            Initialize<JobScheduleRowViewModel>("JobSchedule_NextRun_SummaryAdmin", Populate)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Meta:5")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "NextRun:5"),
            Initialize<JobScheduleRowViewModel>("JobSchedule_LastRun_SummaryAdmin", Populate)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Meta:10")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "LastRun:5"),
        };

        var jobResult = Initialize<JobScheduleRowViewModel>("JobSchedule_Job_SummaryAdmin", Populate)
            .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Job:5");

        // In the List layout, a schedule without a name is already titled with its job.
        if (!string.IsNullOrEmpty(schedule.Name))
        {
            jobResult.Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Tags:5");
        }

        results.Add(jobResult);

        if (job is null)
        {
            results.Add(Initialize<JobScheduleRowViewModel>("JobSchedule_Unavailable_SummaryAdmin", Populate)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Tags:6")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Job:6"));
        }

        if (canManage)
        {
            results.Add(Initialize<JobScheduleRowViewModel>("JobSchedule_Buttons_SummaryAdmin", Populate)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Actions:5")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Actions:5"));
            results.Add(Initialize<JobScheduleRowViewModel>("JobSchedule_ActionsMenuItems_SummaryAdmin", Populate)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "ActionsMenu:5")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "ActionsMenu:5"));
        }

        return Combine(results);
    }

    // Finds the runs the schedules refer to that still exist, at once for all the rows of the list.
    private async Task<HashSet<string>> GetLastRunIdsAsync()
    {
        var schedules = await _session.Query<JobSchedule, JobScheduleIndex>(collection: JobRun.Collection).ListAsync();
        var lastRunIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var batch in schedules.Select(schedule => schedule.LastRunId).Where(runId => !string.IsNullOrEmpty(runId)).Distinct(StringComparer.Ordinal).Chunk(RunsBatchSize))
        {
            var runs = await _session.QueryIndex<JobRunIndex>(index => index.RunId.IsIn(batch), collection: JobRun.Collection).ListAsync();

            lastRunIds.UnionWith(runs.Select(index => index.RunId));
        }

        return lastRunIds;
    }
}
