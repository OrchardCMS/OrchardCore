using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Jobs;
using OrchardCore.Jobs.Models;
using OrchardCore.Locking.Distributed;
using OrchardCore.Workflows.Helpers;
using OrchardCore.Workflows.Models;
using OrchardCore.Workflows.Services;

namespace OrchardCore.Workflows.Jobs;

/// <summary>
/// The parameters of a run of <see cref="WorkflowResumeJob"/>.
/// </summary>
public sealed class WorkflowResumeJobParameters
{
    /// <summary>
    /// Gets or sets the run the workflow instance waits for, as it ended. It is kept here, as a run that succeeded
    /// may be deleted when it ends.
    /// </summary>
    public JobRun CompletedRun { get; set; }
}

/// <summary>
/// Resumes a workflow instance that waits for a job run, when it couldn't be resumed as the run ended, such as when
/// another process was running the instance. It is tried again until the instance is resumed, otherwise the instance
/// would wait forever, as a run only ends once.
/// </summary>
public sealed class WorkflowResumeJob : IJob
{
    /// <summary>
    /// The name of the job.
    /// </summary>
    public const string Name = "WorkflowResume";

    private readonly IDistributedLock _distributedLock;

    public WorkflowResumeJob(IDistributedLock distributedLock)
    {
        _distributedLock = distributedLock;
    }

    public async Task ExecuteAsync(JobExecutionContext context, CancellationToken cancellationToken)
    {
        var run = context.GetParameters<WorkflowResumeJobParameters>().CompletedRun;

        if (run is null || !TryGetWaitingActivity(run, out var workflowId, out _))
        {
            context.LogWarning("No workflow instance waits for the run.");

            return;
        }

        if (!await TryResumeAsync(_distributedLock, run))
        {
            throw new InvalidOperationException($"The workflow '{workflowId}' wasn't resumed: another process holds its lock.");
        }
    }

    /// <summary>
    /// Gets the workflow instance and the activity that wait for a run.
    /// </summary>
    /// <returns><see langword="true"/> when a workflow instance waits for the run.</returns>
    internal static bool TryGetWaitingActivity(JobRun run, out string workflowId, out string activityId)
    {
        workflowId = run.Properties[JobWorkflowKeys.WorkflowId]?.GetValue<string>();
        activityId = run.Properties[JobWorkflowKeys.ActivityId]?.GetValue<string>();

        return run.Properties[JobWorkflowKeys.WaitForCompletion] is JsonValue value && value.TryGetValue<bool>(out var waits) && waits
            && !string.IsNullOrEmpty(workflowId)
            && !string.IsNullOrEmpty(activityId);
    }

    /// <summary>
    /// Resumes the activity that waits for a run. The runs of parallel branches of an instance can end at the same time
    /// on different servers: the instance is read, resumed and saved under its lock, in a scope of its own, so that the
    /// one that comes next starts from what the previous one saved.
    /// </summary>
    /// <returns><see langword="false"/> when another process holds the lock of the instance, or
    /// <see langword="true"/> when the instance was resumed, or doesn't wait for the run anymore.</returns>
    internal static async Task<bool> TryResumeAsync(IDistributedLock distributedLock, JobRun run)
    {
        if (!TryGetWaitingActivity(run, out var workflowId, out var activityId))
        {
            return true;
        }

        Workflow waiting = null;

        await ShellScope.UsingChildScopeAsync(async scope =>
        {
            waiting = await scope.ServiceProvider.GetRequiredService<IWorkflowStore>().GetAsync(workflowId);
        });

        if (FindActivity(waiting, activityId) is null)
        {
            return true;
        }

        var (locker, locked) = await distributedLock.TryAcquireWorkflowExclusiveLockAsync(waiting);

        if (!locked)
        {
            return false;
        }

        await using var acquiredLock = locker;

        await ShellScope.UsingChildScopeAsync(async scope =>
        {
            var workflow = await scope.ServiceProvider.GetRequiredService<IWorkflowStore>().GetAsync(workflowId);

            if (FindActivity(workflow, activityId) is { } activity)
            {
                await scope.ServiceProvider.GetRequiredService<IWorkflowManager>().ResumeWorkflowAsync(workflow, activity, CreateInput(run));
            }
        });

        return true;
    }

    /// <summary>
    /// Queues a run that resumes the workflow instance that waits for a run. It is saved at once, in a scope of its own.
    /// </summary>
    internal static Task QueueAsync(JobRun run)
    {
        TryGetWaitingActivity(run, out var workflowId, out var activityId);

        var parameters = new WorkflowResumeJobParameters
        {
            // Only what the workflow gets from the run, without its log.
            CompletedRun = new JobRun
            {
                RunId = run.RunId,
                JobName = run.JobName,
                Title = run.Title,
                Status = run.Status,
                Error = run.Error,
                Superseded = run.Superseded,
                Trigger = run.Trigger,
                Attempt = run.Attempt,
                StartedUtc = run.StartedUtc,
                CompletedUtc = run.CompletedUtc,
                Result = run.Result?.DeepClone(),
                Properties = run.Properties.DeepClone().AsObject(),
            },
        };

        return ShellScope.UsingChildScopeAsync(scope => scope.ServiceProvider.GetRequiredService<IJobManager>()
            .EnqueueAsync<WorkflowResumeJob>(parameters, request =>
            {
                request.Trigger = JobTriggers.Workflow;
                request.DeduplicationKey = $"{workflowId}:{activityId}:{run.RunId}";
                request.ConcurrencyKey = $"{Name}:{workflowId}";
                request.CorrelationId = workflowId;
            }));
    }

    /// <summary>
    /// Creates the input a workflow is started or resumed with when a run ends.
    /// </summary>
    internal static Dictionary<string, object> CreateInput(JobRun run)
    {
        return new()
        {
            [RunJobTask.RunKey] = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["RunId"] = run.RunId,
                ["JobName"] = run.JobName,
                ["Title"] = run.Title,
                ["Status"] = run.Status.ToString(),
                ["Error"] = run.Error,
                ["Superseded"] = run.Superseded,
                ["Trigger"] = run.Trigger,
                ["Attempt"] = run.Attempt,
                ["StartedUtc"] = run.StartedUtc,
                ["CompletedUtc"] = run.CompletedUtc,
                ["Result"] = run.Result?.DeepClone(),
                [JobWorkflowKeys.WorkflowTypeId] = run.Properties[JobWorkflowKeys.WorkflowTypeId]?.GetValue<string>(),
            },
        };
    }

    private static BlockingActivity FindActivity(Workflow workflow, string activityId)
    {
        return workflow?.BlockingActivities.FirstOrDefault(activity => activity.ActivityId == activityId);
    }
}
