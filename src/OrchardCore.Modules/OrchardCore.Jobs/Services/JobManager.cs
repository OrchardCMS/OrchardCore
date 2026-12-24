using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Entities;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Jobs.Indexes;
using OrchardCore.Jobs.Models;
using OrchardCore.Modules;
using YesSql;
using IIdGenerator = OrchardCore.Entities.IIdGenerator;
using ISession = YesSql.ISession;

namespace OrchardCore.Jobs.Services;

/// <summary>
/// Queues runs of jobs, finds them, and cancels them.
/// </summary>
public sealed class JobManager : IJobManager
{
    private readonly ISession _session;
    private readonly IIdGenerator _idGenerator;
    private readonly IClock _clock;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly JobRunCoordinator _coordinator;
    private readonly JobOptions _jobOptions;
    private readonly string _nodeId;

    public JobManager(
        ISession session,
        IIdGenerator idGenerator,
        IClock clock,
        IHttpContextAccessor httpContextAccessor,
        JobRunCoordinator coordinator,
        IOptions<JobOptions> jobOptions,
        IOptions<NodeOptions> nodeOptions)
    {
        _session = session;
        _idGenerator = idGenerator;
        _clock = clock;
        _httpContextAccessor = httpContextAccessor;
        _coordinator = coordinator;
        _jobOptions = jobOptions.Value;
        _nodeId = nodeOptions.Value.Id;
    }

    /// <inheritdoc />
    public Task<JobRun> EnqueueAsync<TJob>(object parameters = null, Action<JobRequest> configure = null)
        where TJob : class, IJob
    {
        var descriptor = _jobOptions.Find<TJob>()
            ?? throw new InvalidOperationException($"The type '{typeof(TJob)}' is not registered as a job. Register it with 'services.AddJob<{typeof(TJob).Name}>(name)'.");

        return EnqueueAsync(descriptor.Name, parameters, configure);
    }

    /// <inheritdoc />
    public async Task<JobRun> EnqueueAsync(string jobName, object parameters = null, Action<JobRequest> configure = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(jobName);

        var descriptor = _jobOptions.Find(jobName)
            ?? throw new InvalidOperationException($"No job is registered with the name '{jobName}'.");

        var request = new JobRequest();
        configure?.Invoke(request);

        if (request.CancelInProgress && string.IsNullOrEmpty(request.ConcurrencyKey))
        {
            throw new InvalidOperationException($"A run that cancels the runs in progress needs a '{nameof(JobRequest.ConcurrencyKey)}', which tells the runs it replaces.");
        }

        var now = _clock.UtcNow;
        var dueUtc = request.DueUtc ?? now;
        var runParameters = ToJsonObject(parameters);

        if (!string.IsNullOrEmpty(request.DeduplicationKey))
        {
            // The child run that a previous attempt of the parent run queued ends with that attempt: joining it would
            // leave this attempt without its child run.
            var existing = (await QueryActive(descriptor.Name, request.DeduplicationKey).ListAsync())
                .FirstOrDefault(active => !JobRunStore.IsOfAnotherAttempt(active, request.ParentRunId, request.ParentAttempt));

            if (existing is not null)
            {
                if (!request.ReplaceQueued || existing.Status != JobRunStatus.Queued)
                {
                    return existing;
                }

                ReplaceAfterScope(existing.RunId, descriptor.Name, runParameters, request.Title, dueUtc);

                // The caller gets the run as it will be. It is not saved with the current session.
                existing.Parameters = runParameters;
                existing.Title = request.Title;
                existing.DueUtc = dueUtc;

                return existing;
            }
        }

        var run = new JobRun
        {
            RunId = _idGenerator.GenerateUniqueId(),
            JobName = descriptor.Name,
            Title = request.Title,
            Status = JobRunStatus.Queued,
            Trigger = request.Trigger ?? JobTriggers.Code,
            TriggeredBy = request.TriggeredBy ?? GetCurrentUserName(),
            RunAsUserId = request.RunAsUser ? GetCurrentUserId() : null,
            CorrelationId = request.CorrelationId,
            DeduplicationKey = request.DeduplicationKey,
            ConcurrencyKey = request.ConcurrencyKey,
            CancelInProgress = request.CancelInProgress,
            ParentRunId = request.ParentRunId,
            ParentAttempt = request.ParentAttempt,
            ScheduleId = request.ScheduleId,
            RequiredNodeId = request.RequireCurrentNode ? _nodeId : null,
            Parameters = runParameters,
            CreatedUtc = now,
            DueUtc = dueUtc,
            MaxAttempts = Math.Max(1, request.MaxAttempts ?? descriptor.MaxAttempts),
        };

        request.Alter?.Invoke(run);

        await _session.SaveAsync(run, collection: JobRun.Collection);

        Dispatch(run.RunId, run.DueUtc, descriptor.Name);

        return run;
    }

    /// <inheritdoc />
    public async Task<JobRun> GetAsync(string runId)
    {
        if (string.IsNullOrEmpty(runId))
        {
            return null;
        }

        return await JobRunStore.QueryAsync(_session, runId);
    }

    /// <inheritdoc />
    public async Task<JobRun> FindActiveAsync(string jobName, string deduplicationKey)
    {
        if (string.IsNullOrEmpty(jobName) || string.IsNullOrEmpty(deduplicationKey))
        {
            return null;
        }

        return await QueryActive(jobName, deduplicationKey).FirstOrDefaultAsync();
    }

    // The runs of a job with a deduplication key that didn't end.
    private IQuery<JobRun, JobRunIndex> QueryActive(string jobName, string deduplicationKey)
    {
        var name = JobRunIndexProvider.Truncate(jobName, JobRunIndex.MaxJobNameLength);
        var key = JobRunIndexProvider.ToKey(deduplicationKey);
        var queued = nameof(JobRunStatus.Queued);
        var running = nameof(JobRunStatus.Running);
        var waiting = nameof(JobRunStatus.Waiting);

        return _session.Query<JobRun, JobRunIndex>(index => index.DeduplicationKey == key && index.JobName == name && (index.Status == queued || index.Status == running || index.Status == waiting), collection: JobRun.Collection);
    }

    /// <inheritdoc />
    public async Task<JobRun> FindLastAsync(string jobName, string deduplicationKey)
    {
        if (string.IsNullOrEmpty(jobName) || string.IsNullOrEmpty(deduplicationKey))
        {
            return null;
        }

        var name = JobRunIndexProvider.Truncate(jobName, JobRunIndex.MaxJobNameLength);
        var key = JobRunIndexProvider.ToKey(deduplicationKey);

        return await _session
            .Query<JobRun, JobRunIndex>(index => index.DeduplicationKey == key && index.JobName == name, collection: JobRun.Collection)
            .OrderByDescending(index => index.CreatedUtc)
            .FirstOrDefaultAsync();
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<JobRun>> ListChildrenAsync(string parentRunId)
    {
        if (string.IsNullOrEmpty(parentRunId))
        {
            return Task.FromResult<IReadOnlyList<JobRun>>([]);
        }

        return JobRunStore.QueryChildrenAsync(_session, parentRunId);
    }

    /// <inheritdoc />
    public Task<bool> CancelAsync(string runId, string canceledBy = null)
    {
        return _coordinator.CancelAsync(runId, canceledBy);
    }

    /// <inheritdoc />
    public async Task<JobRun> RerunAsync(string runId, string triggeredBy = null)
    {
        var run = await GetAsync(runId);

        // Only the runs of a job that can be run from the admin are run again: the others only make sense with the
        // parameters their module queues them with, and may need more than managing the jobs.
        if (run is null || !run.IsCompleted || _jobOptions.Find(run.JobName) is not { CanRunManually: true })
        {
            return null;
        }

        return await EnqueueAsync(run.JobName, run.Parameters, request =>
        {
            request.Title = run.Title;
            request.Trigger = JobTriggers.Manual;
            request.TriggeredBy = triggeredBy;
            request.DeduplicationKey = run.DeduplicationKey;
            request.ConcurrencyKey = run.ConcurrencyKey;
            request.CancelInProgress = run.CancelInProgress;
            request.MaxAttempts = run.MaxAttempts;
            request.RequireCurrentNode = run.RequiredNodeId is not null;
            request.RunAsUser = run.RunAsUserId is not null;
        });
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(string runId)
    {
        var run = await GetAsync(runId);

        if (run is null || !run.IsCompleted)
        {
            return false;
        }

        // A child run is kept while its parent didn't end, as the parent tells from its child runs how its work went.
        if (!string.IsNullOrEmpty(run.ParentRunId) && await GetAsync(run.ParentRunId) is { IsCompleted: false })
        {
            return false;
        }

        // The runs it queued are deleted with it, as are the ones they queued.
        foreach (var descendant in await JobRunStore.QueryDescendantsAsync(_session, runId))
        {
            _session.Delete(descendant, collection: JobRun.Collection);
        }

        _session.Delete(run, collection: JobRun.Collection);

        return true;
    }

    // Starts the run on this server once the current scope committed it. Another server starts it otherwise.
    private static void Dispatch(string runId, DateTime dueUtc, string jobName)
    {
        ShellScope.AddDeferredTask(scope =>
        {
            scope.ServiceProvider.GetRequiredService<JobRunDispatcher>().Dispatch(runId, dueUtc, jobName);

            return Task.CompletedTask;
        });
    }

    // Changes a queued run once the current scope completes, and not at all when it fails. It is changed in a scope of
    // its own, with a concurrency check, so a run that a server takes at the same time isn't queued again by this change,
    // and the changes of the current scope are not lost with it.
    private static void ReplaceAfterScope(string runId, string jobName, JsonObject parameters, string title, DateTime dueUtc)
    {
        var failed = false;

        ShellScope.AddExceptionHandler((_, _) =>
        {
            failed = true;

            return Task.CompletedTask;
        });

        ShellScope.AddDeferredTask(async scope =>
        {
            if (failed)
            {
                return;
            }

            var (_, outcome) = await JobRunStore.UpdateAsync(runId, run =>
            {
                if (run.Status != JobRunStatus.Queued)
                {
                    return false;
                }

                run.Parameters = parameters?.DeepClone().AsObject();
                run.Title = title;
                run.DueUtc = dueUtc;

                return true;
            });

            if (outcome != JobRunUpdateOutcome.Saved)
            {
                scope.ServiceProvider.GetRequiredService<ILogger<JobManager>>()
                    .LogWarning("The job run '{RunId}' of the job '{JobName}' started before its parameters were replaced: it keeps the ones it was queued with.", runId, jobName);

                return;
            }

            scope.ServiceProvider.GetRequiredService<JobRunDispatcher>().Dispatch(runId, dueUtc, jobName);
        });
    }

    private string GetCurrentUserName()
    {
        var httpContext = _httpContextAccessor.HttpContext;

        // A run queued from the background, such as by another run, has no user of its own.
        if (httpContext is null || httpContext.Items.ContainsKey("IsBackground"))
        {
            return null;
        }

        return httpContext.User?.Identity?.Name;
    }

    private string GetCurrentUserId()
    {
        // In the background, only a run that executes as a user has one, which the runs it queues can execute as too.
        return _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    private static JsonObject ToJsonObject(object parameters)
    {
        return parameters switch
        {
            null => null,
            JsonObject jsonObject => jsonObject.DeepClone().AsObject(),
            _ => JObject.FromObject(parameters, JOptions.Default),
        };
    }
}
