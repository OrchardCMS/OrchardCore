using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Jobs.Indexes;
using OrchardCore.Jobs.Models;
using YesSql;
using YesSql.Services;

namespace OrchardCore.Jobs.Services;

/// <summary>
/// What happened when a run was changed.
/// </summary>
internal enum JobRunUpdateOutcome
{
    /// <summary>
    /// The run was changed and saved.
    /// </summary>
    Saved,

    /// <summary>
    /// The run doesn't exist anymore.
    /// </summary>
    NotFound,

    /// <summary>
    /// The change didn't apply to the run as it is now.
    /// </summary>
    Refused,

    /// <summary>
    /// Another scope, possibly on another server, changed the run at the same time.
    /// </summary>
    Conflict,
}

/// <summary>
/// Reads and changes runs, each time in a scope and a database session of its own, so a change is committed at once,
/// whatever the caller does with its own session.
/// </summary>
/// <remarks>
/// Every change is saved with an optimistic concurrency check: the run is only saved if nobody changed it since it
/// was read. That is what lets a single server take a run, without a distributed lock: when two servers change a
/// queued run into a running one at the same time, one of them gets a conflict.
/// </remarks>
internal static class JobRunStore
{
    private const int MaxAttempts = 5;

    /// <summary>
    /// Reads a run in a scope of its own, so the caller gets what is committed.
    /// </summary>
    public static async Task<JobRun> LoadAsync(string runId)
    {
        JobRun run = null;

        await ShellScope.UsingChildScopeAsync(async scope =>
        {
            run = await QueryAsync(scope.ServiceProvider.GetRequiredService<ISession>(), runId);
        });

        return run;
    }

    /// <summary>
    /// Reads a run with a session.
    /// </summary>
    /// <remarks>
    /// Don't use <c>FirstOrDefaultAsync()</c>: with query gating it can return the result of an identical query that started earlier, so
    /// the run as it was before the last change was committed. <c>ListAsync()</c> always queries the database.
    /// </remarks>
    public static async Task<JobRun> QueryAsync(ISession session, string runId)
    {
        var runs = await session.Query<JobRun, JobRunIndex>(index => index.RunId == runId, collection: JobRun.Collection).ListAsync();

        return runs.Count > 0 ? runs[0] : null;
    }

    /// <summary>
    /// Lists the child runs of a run in a scope of its own, the oldest first.
    /// </summary>
    public static async Task<IReadOnlyList<JobRun>> LoadChildrenAsync(string parentRunId)
    {
        IReadOnlyList<JobRun> children = [];

        await ShellScope.UsingChildScopeAsync(async scope =>
        {
            children = await QueryChildrenAsync(scope.ServiceProvider.GetRequiredService<ISession>(), parentRunId);
        });

        return children;
    }

    /// <summary>
    /// Lists the child runs of a run with a session, the oldest first.
    /// </summary>
    public static async Task<IReadOnlyList<JobRun>> QueryChildrenAsync(ISession session, string parentRunId)
    {
        var children = await session.Query<JobRun, JobRunIndex>(index => index.ParentRunId == parentRunId, collection: JobRun.Collection)
            .OrderBy(index => index.CreatedUtc)
            .ListAsync();

        return children.ToList();
    }

    /// <summary>
    /// Tells whether a child run belongs to an attempt of its parent run. The one that doesn't tell which attempt queued
    /// it belongs to any.
    /// </summary>
    public static bool IsOfAttempt(JobRun child, int attempt)
    {
        return child.ParentAttempt == 0 || child.ParentAttempt == attempt;
    }

    /// <summary>
    /// Tells when a run that ends along with its child runs ended: now, unless one of them ended later, such as after
    /// the clock was read, or on a server whose clock is ahead. So such a run never ends before its child runs.
    /// </summary>
    public static DateTime GetEndUtc(DateTime utcNow, IEnumerable<JobRun> children)
    {
        return children.Max(child => child.CompletedUtc) is { } lastEndUtc && lastEndUtc > utcNow ? lastEndUtc : utcNow;
    }

    /// <summary>
    /// Tells whether a run was queued by another attempt of the parent run of a child run. Such a run is canceled with
    /// its attempt, so it doesn't do the work of the child run, even when both have the same deduplication key.
    /// </summary>
    /// <param name="run">The run to check.</param>
    /// <param name="parentRunId">The parent run of the child run, or <see langword="null"/> when it has none.</param>
    /// <param name="parentAttempt">The attempt of the parent run that queues the child run, or 0 when it is not known.</param>
    public static bool IsOfAnotherAttempt(JobRun run, string parentRunId, int parentAttempt)
    {
        return !string.IsNullOrEmpty(parentRunId)
            && run.ParentRunId == parentRunId
            && parentAttempt != 0
            && !IsOfAttempt(run, parentAttempt);
    }

    /// <summary>
    /// Lists the runs a run queued, and the ones they queued in turn, with a session. Each level is read in batches.
    /// </summary>
    public static async Task<IReadOnlyList<JobRun>> QueryDescendantsAsync(ISession session, string runId)
    {
        const int batchSize = 100;

        var descendants = new List<JobRun>();
        var parents = new List<string> { runId };

        while (parents.Count > 0)
        {
            var next = new List<string>();

            foreach (var batch in parents.Chunk(batchSize))
            {
                foreach (var child in await session.Query<JobRun, JobRunIndex>(index => index.ParentRunId.IsIn(batch), collection: JobRun.Collection).ListAsync())
                {
                    descendants.Add(child);
                    next.Add(child.RunId);
                }
            }

            parents = next;
        }

        return descendants;
    }

    /// <summary>
    /// Changes a run in a scope of its own, and tries again when another scope changed it at the same time.
    /// </summary>
    /// <param name="runId">The run.</param>
    /// <param name="change">Changes the run, and returns <see langword="false"/> when the change doesn't apply.</param>
    /// <returns>The run as it was saved, or <see langword="null"/>, and what happened.</returns>
    public static Task<(JobRun Run, JobRunUpdateOutcome Outcome)> UpdateAsync(string runId, Func<JobRun, bool> change)
    {
        return UpdateAsync(runId, (session, run) => Task.FromResult(change(run)));
    }

    /// <summary>
    /// Changes a run in a scope of its own, and tries again when another scope changed it at the same time.
    /// </summary>
    /// <param name="runId">The run.</param>
    /// <param name="change">Changes the run, and returns <see langword="false"/> when the change doesn't apply. It
    /// gets the session the run was read with, to check other runs first.</param>
    /// <returns>The run as it was saved, or <see langword="null"/>, and what happened.</returns>
    public static async Task<(JobRun Run, JobRunUpdateOutcome Outcome)> UpdateAsync(string runId, Func<ISession, JobRun, Task<bool>> change)
    {
        var result = (Run: (JobRun)null, Outcome: JobRunUpdateOutcome.Conflict);

        for (var attempt = 0; attempt < MaxAttempts && result.Outcome == JobRunUpdateOutcome.Conflict; attempt++)
        {
            result = await TryUpdateAsync(runId, change);
        }

        return result;
    }

    /// <summary>
    /// Changes a run in a scope of its own, once: a conflict means another scope changed the run at the same time.
    /// </summary>
    /// <param name="runId">The run.</param>
    /// <param name="change">Changes the run, and returns <see langword="false"/> when the change doesn't apply. It
    /// gets the session the run was read with, to check other runs first.</param>
    /// <param name="deletes">Tells, once the change applied, whether the run is deleted instead of kept. It is deleted
    /// with the same concurrency check and in the same transaction, so nobody sees the run as it was changed.</param>
    /// <returns>The run as it was saved, or <see langword="null"/>, and what happened.</returns>
    public static async Task<(JobRun Run, JobRunUpdateOutcome Outcome)> TryUpdateAsync(string runId, Func<ISession, JobRun, Task<bool>> change, Func<bool> deletes = null)
    {
        var result = (Run: (JobRun)null, Outcome: JobRunUpdateOutcome.NotFound);

        await ShellScope.UsingChildScopeAsync(async scope =>
        {
            var session = scope.ServiceProvider.GetRequiredService<ISession>();
            var run = await QueryAsync(session, runId);

            if (run is null)
            {
                return;
            }

            if (!await change(session, run))
            {
                result = (run, JobRunUpdateOutcome.Refused);

                return;
            }

            await session.SaveAsync(run, checkConcurrency: true, collection: JobRun.Collection);

            try
            {
                if (deletes?.Invoke() == true)
                {
                    // Deleting a document doesn't check its version, while saving it does.
                    await session.FlushAsync();
                    session.Delete(run, collection: JobRun.Collection);
                }

                // Commit now, to know here whether the run was changed by another scope in between.
                await session.SaveChangesAsync();
                result = (run, JobRunUpdateOutcome.Saved);
            }
            catch (ConcurrencyException)
            {
                result = (null, JobRunUpdateOutcome.Conflict);
            }
        });

        return result;
    }

    /// <summary>
    /// Tells whether a run was queued after another one. The answer is the same on every server, for two runs that
    /// were queued at the same time as well.
    /// </summary>
    public static bool IsMoreRecent(JobRun run, JobRun other)
    {
        return run.CreatedUtc > other.CreatedUtc || (run.CreatedUtc == other.CreatedUtc && run.Id > other.Id);
    }

    /// <summary>
    /// Adds a message to the log of a run, unless the log is full.
    /// </summary>
    public static void AddLog(JobRun run, DateTime utc, Microsoft.Extensions.Logging.LogLevel level, string message)
    {
        if (run.Log.Count < JobRun.MaxLogEntries)
        {
            run.Log.Add(new JobLogEntry { Utc = utc, Level = level, Message = message });
        }
    }
}
