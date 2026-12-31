using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Jobs.Indexes;
using OrchardCore.Jobs.Models;
using OrchardCore.Modules;
using YesSql;

namespace OrchardCore.Jobs.Services;

/// <summary>
/// Does what follows the end of a run, whichever way it ended: tells the handlers, completes its parent run once
/// all its child runs ended, starts the next run that waited for it, and deletes the previous ones when its job
/// doesn't keep succeeded runs.
/// </summary>
public sealed class JobRunCoordinator
{
    /// <summary>
    /// The error of a run that a more recent run replaced.
    /// </summary>
    internal const string SupersededError = "The run was superseded by a more recent run.";

    // How many succeeded runs are looked at when a run ends. There are more only when a job used to keep them: the others
    // are deleted as its next runs end.
    private const int SucceededRunsBatchSize = 20;

    private readonly JobRunDispatcher _dispatcher;
    private readonly JobRunTracker _tracker;
    private readonly JobOptions _jobOptions;
    private readonly IClock _clock;
    private readonly ILogger _logger;

    public JobRunCoordinator(
        JobRunDispatcher dispatcher,
        JobRunTracker tracker,
        IOptions<JobOptions> jobOptions,
        IClock clock,
        ILogger<JobRunCoordinator> logger)
    {
        _dispatcher = dispatcher;
        _tracker = tracker;
        _jobOptions = jobOptions.Value;
        _clock = clock;
        _logger = logger;
    }

    /// <summary>
    /// Does what follows the end of a run. Call it once the end of the run is committed.
    /// </summary>
    /// <param name="run">The run that ended.</param>
    /// <returns>A task that completes when the handlers were called and the parent run was checked.</returns>
    public async Task OnCompletedAsync(JobRun run)
    {
        ArgumentNullException.ThrowIfNull(run);

        await ShellScope.UsingChildScopeAsync(scope =>
        {
            var handlers = scope.ServiceProvider.GetServices<IJobRunHandler>();

            return handlers.InvokeAsync((handler, completed) => handler.CompletedAsync(completed), run, _logger);
        });

        if (!string.IsNullOrEmpty(run.ParentRunId))
        {
            await TryCompleteParentAsync(run.ParentRunId);
        }
        else if (run.Status == JobRunStatus.Succeeded && _jobOptions.Find(run.JobName) is { KeepSucceededRuns: false })
        {
            // A child run is kept with its parent, which is what tells how the whole work went.
            await DeletePreviousSucceededAsync(run);
        }

        if (!string.IsNullOrEmpty(run.ConcurrencyKey))
        {
            await DispatchNextAsync(run.ConcurrencyKey);
        }
    }

    /// <summary>
    /// Cancels a run that didn't end, and its child runs. A run that didn't start is canceled at once. A running
    /// run is asked to stop: at once when it executes on this server, at the next heartbeat of its server otherwise.
    /// </summary>
    /// <param name="runId">The run.</param>
    /// <param name="canceledBy">Who cancels the run, for its log.</param>
    /// <param name="supersededBy">
    /// The more recent run that replaces the run, when that is why it is canceled. The run is then only canceled if
    /// it was queued before that run.
    /// </param>
    /// <returns><see langword="true"/> when the run was canceled, or asked to stop.</returns>
    public Task<bool> CancelAsync(string runId, string canceledBy = null, JobRun supersededBy = null)
    {
        return CancelAsync(runId, canceledBy, superseded: supersededBy is not null, supersededBy);
    }

    private async Task<bool> CancelAsync(string runId, string canceledBy, bool superseded, JobRun queuedBefore)
    {
        if (string.IsNullOrEmpty(runId))
        {
            return false;
        }

        var now = _clock.UtcNow;
        var completed = false;

        var (run, outcome) = await JobRunStore.UpdateAsync(runId, run =>
        {
            if (run.IsCompleted)
            {
                return false;
            }

            // A run is only replaced by a run that was queued after it, and is asked to stop once.
            if (superseded && ((queuedBefore is not null && !JobRunStore.IsMoreRecent(queuedBefore, run)) || (run.Status == JobRunStatus.Running && run.CancellationRequested)))
            {
                return false;
            }

            completed = false;
            JobRunStore.AddLog(run, now, LogLevel.Warning, superseded
                ? "Cancellation requested: a more recent run replaces this one."
                : $"Cancellation requested by {canceledBy ?? "the system"}.");

            if (superseded)
            {
                run.Superseded = true;
            }

            if (run.Status == JobRunStatus.Running)
            {
                // Its server stops it at its next heartbeat, and records its end.
                run.CancellationRequested = true;
            }
            else
            {
                run.Error = superseded
                    ? SupersededError
                    : run.Status == JobRunStatus.Waiting
                        ? "The run was canceled while it waited for its child runs."
                        : "The run was canceled before it started.";
                run.Status = JobRunStatus.Canceled;
                run.CompletedUtc = now;
                completed = true;
            }

            return true;
        });

        if (outcome != JobRunUpdateOutcome.Saved)
        {
            return false;
        }

        // A run that executes on this server stops at once.
        _tracker.TryCancel(runId);

        // The child runs end with their parent, whenever they were queued.
        foreach (var child in await JobRunStore.LoadChildrenAsync(runId))
        {
            if (!child.IsCompleted)
            {
                await CancelAsync(child.RunId, canceledBy, superseded, queuedBefore: null);
            }
        }

        if (completed)
        {
            await OnCompletedAsync(run);
        }

        return true;
    }

    /// <summary>
    /// Cancels the child runs that an attempt of a run queued, or an earlier one, and that didn't end. Call it once that
    /// attempt failed: nothing waits for them anymore, and the next attempt, if any, queues its own.
    /// </summary>
    /// <param name="parentRunId">The run whose attempt failed.</param>
    /// <param name="attempt">The attempt that failed.</param>
    /// <returns>A task that completes when the child runs were canceled, or asked to stop.</returns>
    public async Task CancelChildrenAsync(string parentRunId, int attempt)
    {
        foreach (var child in await JobRunStore.LoadChildrenAsync(parentRunId))
        {
            if (!child.IsCompleted && child.ParentAttempt <= attempt)
            {
                await CancelAsync(child.RunId);
            }
        }
    }

    /// <summary>
    /// Completes a run that waits for its child runs, once they all ended: it succeeds when they all succeeded. The child
    /// runs of its previous attempts don't count.
    /// </summary>
    /// <param name="parentRunId">The run that waits for its child runs.</param>
    /// <returns>A task that completes when the run was checked.</returns>
    public async Task TryCompleteParentAsync(string parentRunId)
    {
        var now = _clock.UtcNow;

        var (parent, outcome) = await JobRunStore.UpdateAsync(parentRunId, async (session, run) =>
        {
            if (run.Status != JobRunStatus.Waiting)
            {
                return false;
            }

            // Read once the run is known to wait: all the child runs of its last attempt are saved by then.
            var children = (await JobRunStore.QueryChildrenAsync(session, parentRunId))
                .Where(child => JobRunStore.IsOfAttempt(child, run.Attempt))
                .ToList();

            if (children.Any(child => !child.IsCompleted))
            {
                return false;
            }

            var failed = children.Count(child => child.Status != JobRunStatus.Succeeded);

            run.CompletedUtc = JobRunStore.GetEndUtc(now, children);
            run.HeartbeatUtc = now;

            if (failed == 0)
            {
                run.Status = JobRunStatus.Succeeded;
                run.Progress = 100;
            }
            else
            {
                run.Status = JobRunStatus.Failed;
                run.Error = $"{failed} of its {children.Count} child runs didn't succeed.";
                JobRunStore.AddLog(run, now, LogLevel.Error, run.Error);
            }

            return true;
        });

        if (outcome == JobRunUpdateOutcome.Saved)
        {
            await OnCompletedAsync(parent);
        }
    }

    // Starts the oldest run that waited for a run with the same concurrency key to end.
    private async Task DispatchNextAsync(string concurrencyKey)
    {
        var key = JobRunIndexProvider.ToKey(concurrencyKey);
        var queued = nameof(JobRunStatus.Queued);
        var now = _clock.UtcNow;
        JobRunIndex next = null;

        await ShellScope.UsingChildScopeAsync(async scope =>
        {
            next = await scope.ServiceProvider.GetRequiredService<ISession>()
                .QueryIndex<JobRunIndex>(index => index.ConcurrencyKey == key && index.Status == queued && index.DueUtc <= now, collection: JobRun.Collection)
                .OrderBy(index => index.DueUtc)
                .FirstOrDefaultAsync();
        });

        if (next is not null)
        {
            _dispatcher.Dispatch(next.RunId, jobName: next.JobName);
        }
    }

    // Deletes the succeeded runs of a job that doesn't keep them, except the last one of the same schedule, or the last one
    // queued without a schedule: it is what tells when the job last ran, and that it succeeded since it last failed. When
    // several runs end at once, the last one to look sees them all, so a single one is left.
    private static async Task DeletePreviousSucceededAsync(JobRun run)
    {
        var jobName = JobRunIndexProvider.Truncate(run.JobName, JobRunIndex.MaxJobNameLength);
        var scheduleId = JobRunIndexProvider.Truncate(run.ScheduleId, JobRunIndex.MaxKeyLength);
        var succeeded = nameof(JobRunStatus.Succeeded);
        string[] previousIds = [];

        await ShellScope.UsingChildScopeAsync(async scope =>
        {
            var session = scope.ServiceProvider.GetRequiredService<ISession>();
            var query = session.QueryIndex<JobRunIndex>(index => index.JobName == jobName && index.Status == succeeded && index.ParentRunId == null, collection: JobRun.Collection);

            query = scheduleId is null
                ? query.Where(index => index.ScheduleId == null)
                : query.Where(index => index.ScheduleId == scheduleId);

            var runs = await query
                .OrderByDescending(index => index.CreatedUtc)
                .ThenByDescending(index => index.DocumentId)
                .Take(SucceededRunsBatchSize)
                .ListAsync();

            previousIds = runs.Skip(1).Select(index => index.RunId).ToArray();

            if (previousIds.Length > 0 && scheduleId is not null)
            {
                // The schedule refers to the run of its last occurrence, also once it was run by hand since.
                var schedules = await session.Query<JobSchedule, JobScheduleIndex>(index => index.ScheduleId == scheduleId, collection: JobRun.Collection).ListAsync();
                var lastRunIds = schedules.Select(schedule => schedule.LastRunId).ToHashSet(StringComparer.Ordinal);

                previousIds = previousIds.Where(runId => !lastRunIds.Contains(runId)).ToArray();
            }
        });

        foreach (var previousId in previousIds)
        {
            await DeleteWithChildrenAsync(previousId);
        }
    }

    private static Task DeleteWithChildrenAsync(string runId)
    {
        return ShellScope.UsingChildScopeAsync(async scope =>
        {
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            foreach (var descendant in await JobRunStore.QueryDescendantsAsync(session, runId))
            {
                session.Delete(descendant, collection: JobRun.Collection);
            }

            var run = await JobRunStore.QueryAsync(session, runId);

            if (run is not null)
            {
                session.Delete(run, collection: JobRun.Collection);
            }
        });
    }
}
