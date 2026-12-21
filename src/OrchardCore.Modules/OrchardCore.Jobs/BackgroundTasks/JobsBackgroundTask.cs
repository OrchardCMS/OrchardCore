using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.BackgroundTasks;
using OrchardCore.Jobs.Indexes;
using OrchardCore.Jobs.Models;
using OrchardCore.Jobs.Services;
using OrchardCore.Modules;
using YesSql;
using YesSql.Services;

namespace OrchardCore.Jobs.BackgroundTasks;

/// <summary>
/// Every minute, on every server: queues the runs of the schedules that are due, starts the queued runs that are
/// due, takes care of the runs whose server stopped, and deletes the old runs. It never executes a run itself, so a
/// long run doesn't hold up the other background tasks.
/// </summary>
/// <remarks>
/// This is a background task, and not a job, because every server has to do it: each server offers to execute the
/// runs. It takes no lock, as what it changes is saved with a concurrency check: when two servers do the same thing
/// at once, one of them is ignored.
/// </remarks>
[BackgroundTask(
    Title = "Jobs",
    Schedule = "* * * * *",
    IsRequired = true,
    Description = "Queues the runs of the job schedules that are due, starts the queued job runs, and cleans up the old ones.")]
public sealed class JobsBackgroundTask : IBackgroundTask
{
    private const int BatchSize = 50;

    // A run this server claims to execute, but doesn't, was left by an earlier process with the same identifier.
    private static readonly TimeSpan _orphanedAfter = TimeSpan.FromMinutes(1);

    public async Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        var session = serviceProvider.GetRequiredService<ISession>();
        var clock = serviceProvider.GetRequiredService<IClock>();
        var dispatcher = serviceProvider.GetRequiredService<JobRunDispatcher>();
        var tracker = serviceProvider.GetRequiredService<JobRunTracker>();
        var coordinator = serviceProvider.GetRequiredService<JobRunCoordinator>();
        var scheduleManager = serviceProvider.GetRequiredService<JobScheduleManager>();
        var state = serviceProvider.GetRequiredService<JobsState>();
        var options = serviceProvider.GetRequiredService<IOptions<JobExecutionOptions>>().Value;
        var jobOptions = serviceProvider.GetRequiredService<IOptions<JobOptions>>().Value;
        var nodeId = serviceProvider.GetRequiredService<IOptions<NodeOptions>>().Value.Id;
        var logger = serviceProvider.GetRequiredService<ILogger<JobsBackgroundTask>>();

        // The schedules the jobs declare are created once per start of the tenant; the admin creates them as well.
        if (!state.DeclaredSchedulesEnsured)
        {
            await scheduleManager.EnsureDeclaredAsync();
            await session.SaveChangesAsync(cancellationToken);
            state.DeclaredSchedulesEnsured = true;
        }

        // A schedule that follows the time zone of the site moves with it, before its occurrences are looked at.
        await scheduleManager.RefreshNextOccurrencesAsync();
        await scheduleManager.QueueDueAsync();

        var now = clock.UtcNow;
        var queued = nameof(JobRunStatus.Queued);
        var running = nameof(JobRunStatus.Running);
        var waiting = nameof(JobRunStatus.Waiting);

        // A run misses several heartbeats before it is considered abandoned, whatever their interval: a run can
        // still execute in the previous context of a tenant that was reloaded, which this context doesn't track.
        var missedHeartbeats = options.HeartbeatInterval * 3;
        var staleBefore = now - (options.AbandonedAfter > missedHeartbeats ? options.AbandonedAfter : missedHeartbeats);

        // Runs normally start when the request that queued them ends; start the ones that are due since, or soon.
        // Only the runs this server can take are looked at, so the ones it can't don't fill the batch: the runs of
        // the jobs that are registered, that no server must execute or this one must, and whose concurrency key is
        // not the one of a running run, which starts the next run of its key when it ends. A job of which this server
        // already holds many runs is left out as well, so a long queue of its runs doesn't hide the runs of the others.
        var pendingCounts = dispatcher.GetPendingCounts();
        var jobNames = jobOptions.Jobs.Keys
            .Select(name => JobRunIndexProvider.Truncate(name, JobRunIndex.MaxJobNameLength))
            .Where(name => pendingCounts.GetValueOrDefault(name) < BatchSize)
            .ToArray();

        if (jobNames.Length > 0)
        {
            var runningKeys = (await session.QueryIndex<JobRunIndex>(index => index.Status == running && index.ConcurrencyKey != null, collection: JobRun.Collection)
                .ListAsync(cancellationToken))
                .Select(index => index.ConcurrencyKey)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            var dueBefore = now.AddMinutes(1);
            var dispatched = 0;
            var offset = 0;
            int count;

            // The runs this server already holds, which are still queued while they wait for a slot, don't count: the
            // ones behind them are looked at too.
            do
            {
                var dueQuery = session.QueryIndex<JobRunIndex>(index => index.Status == queued && index.DueUtc <= dueBefore && index.JobName.IsIn(jobNames)
                    && (index.RequiredNodeId == null || index.RequiredNodeId == nodeId), collection: JobRun.Collection);

                if (runningKeys.Length > 0)
                {
                    dueQuery = dueQuery.Where(index => index.ConcurrencyKey == null || index.ConcurrencyKey.IsNotIn(runningKeys));
                }

                var due = (await dueQuery
                    .OrderBy(index => index.DueUtc)
                    .ThenBy(index => index.DocumentId)
                    .Skip(offset)
                    .Take(BatchSize)
                    .ListAsync(cancellationToken)).ToList();

                dispatched += due.Count(run => dispatcher.Dispatch(run.RunId, run.DueUtc, run.JobName));
                count = due.Count;
                offset += count;
            }
            while (count == BatchSize && dispatched < BatchSize);
        }

        // A run that only another server may execute, and that it didn't execute for a long time, fails when that
        // server shows no sign of life: it stopped. A server that is alive reports on the runs it executes, which
        // are the ones a run of the same server waits for.
        var pinnedBefore = now - (options.AbandonedAfter * 3);
        var pinned = await session.QueryIndex<JobRunIndex>(index => index.Status == queued && index.RequiredNodeId != null && index.RequiredNodeId != nodeId && index.DueUtc < pinnedBefore, collection: JobRun.Collection)
            .OrderBy(index => index.DueUtc)
            .Take(BatchSize)
            .ListAsync(cancellationToken);

        foreach (var run in pinned)
        {
            var requiredNodeId = run.RequiredNodeId;
            var isAlive = await session.QueryIndex<JobRunIndex>(index => index.Status == running && index.NodeId == requiredNodeId && index.HeartbeatUtc >= staleBefore, collection: JobRun.Collection)
                .FirstOrDefaultAsync(cancellationToken) is not null;

            if (!isAlive)
            {
                await FailPinnedAsync(run.RunId);
            }
        }

        // A run that stopped reporting was abandoned by its server, such as when it restarted.
        var orphanedBefore = now - (_orphanedAfter > missedHeartbeats ? _orphanedAfter : missedHeartbeats);
        var stale = await session.QueryIndex<JobRunIndex>(index => index.Status == running && (index.HeartbeatUtc < staleBefore || (index.NodeId == nodeId && index.HeartbeatUtc < orphanedBefore)), collection: JobRun.Collection)
            .Take(BatchSize)
            .ListAsync(cancellationToken);

        foreach (var run in stale)
        {
            if (tracker.IsRunning(run.RunId))
            {
                continue;
            }

            await AbandonAsync(run.RunId);
        }

        // A run completes with its last child run; check the ones whose child runs ended at the same time. The
        // waiting runs are checked a batch at a time, the next batch each time, so that all of them are checked.
        var waitingRuns = (await session.QueryIndex<JobRunIndex>(index => index.Status == waiting, collection: JobRun.Collection)
            .OrderBy(index => index.DocumentId)
            .Skip(state.WaitingRunsOffset)
            .Take(BatchSize)
            .ListAsync(cancellationToken)).ToList();

        state.WaitingRunsOffset = waitingRuns.Count < BatchSize ? 0 : state.WaitingRunsOffset + BatchSize;

        foreach (var run in waitingRuns)
        {
            await coordinator.TryCompleteParentAsync(run.RunId);
        }

        if (options.RunRetentionDays > 0)
        {
            var completedBefore = now.AddDays(-options.RunRetentionDays);
            var old = await session.Query<JobRun, JobRunIndex>(index => index.CompletedUtc != null && index.CompletedUtc < completedBefore, collection: JobRun.Collection)
                .Take(100)
                .ListAsync(cancellationToken);

            // A child run is kept while its parent didn't end, as the parent tells from its child runs how its work
            // went.
            var parentIds = old.Select(run => run.ParentRunId).Where(parentRunId => !string.IsNullOrEmpty(parentRunId)).Distinct(StringComparer.Ordinal).ToArray();
            var activeParentIds = parentIds.Length == 0
                ? []
                : (await session.QueryIndex<JobRunIndex>(index => index.RunId.IsIn(parentIds) && index.CompletedUtc == null, collection: JobRun.Collection)
                    .ListAsync(cancellationToken))
                    .Select(index => index.RunId)
                    .ToHashSet(StringComparer.Ordinal);

            foreach (var run in old)
            {
                if (run.ParentRunId is not null && activeParentIds.Contains(run.ParentRunId))
                {
                    continue;
                }

                session.Delete(run, collection: JobRun.Collection);
            }
        }

        async Task AbandonAsync(string runId)
        {
            var requeued = false;

            var (run, outcome) = await JobRunStore.UpdateAsync(runId, run =>
            {
                // Its server reported in between, or recorded its end. The run is checked as it is read here, as
                // the dates of the index don't have the precision of the dates of the document.
                if (run.Status != JobRunStatus.Running
                    || !(run.HeartbeatUtc < staleBefore || (run.NodeId == nodeId && run.HeartbeatUtc < orphanedBefore)))
                {
                    return false;
                }

                const string message = "The server that was executing the run stopped.";

                if (run.CancellationRequested)
                {
                    // Its cancellation was requested, which its server didn't record: it isn't tried again.
                    run.Status = JobRunStatus.Canceled;
                    run.CompletedUtc = now;
                    run.Error = run.Superseded ? JobRunCoordinator.SupersededError : "The run was canceled.";
                    requeued = false;
                }
                else if (run.Attempt < run.MaxAttempts)
                {
                    run.Status = JobRunStatus.Queued;
                    run.DueUtc = now;
                    run.NodeId = null;
                    JobRunStore.AddLog(run, now, LogLevel.Warning, $"Attempt {run.Attempt} of {run.MaxAttempts} failed: {message}");
                    requeued = true;
                }
                else
                {
                    run.Status = JobRunStatus.Failed;
                    run.CompletedUtc = now;
                    run.Error = message;
                    JobRunStore.AddLog(run, now, LogLevel.Error, message);
                    requeued = false;
                }

                return true;
            });

            if (outcome != JobRunUpdateOutcome.Saved)
            {
                return;
            }

            logger.LogWarning("The job run '{RunId}' stopped reporting and was {Outcome}.", runId, requeued ? "queued again" : run.Status == JobRunStatus.Canceled ? "canceled" : "marked as failed");

            // The child runs its attempt already queued don't outlive it.
            await coordinator.CancelChildrenAsync(runId, run.Attempt);

            if (requeued)
            {
                dispatcher.Dispatch(runId, jobName: run.JobName);
            }
            else
            {
                await coordinator.OnCompletedAsync(run);
            }
        }

        async Task FailPinnedAsync(string runId)
        {
            const string message = "The server that had to execute the run stopped before executing it.";

            var (run, outcome) = await JobRunStore.UpdateAsync(runId, run =>
            {
                if (run.Status != JobRunStatus.Queued || run.RequiredNodeId is null || run.RequiredNodeId == nodeId || run.DueUtc >= pinnedBefore)
                {
                    return false;
                }

                run.Status = JobRunStatus.Failed;
                run.CompletedUtc = now;
                run.Error = message;
                JobRunStore.AddLog(run, now, LogLevel.Error, message);

                return true;
            });

            if (outcome == JobRunUpdateOutcome.Saved)
            {
                logger.LogWarning("The job run '{RunId}' failed: {Message}", runId, message);
                await coordinator.OnCompletedAsync(run);
            }
        }
    }
}
