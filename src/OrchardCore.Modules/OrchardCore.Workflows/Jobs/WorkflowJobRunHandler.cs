using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Jobs;
using OrchardCore.Jobs.Models;
using OrchardCore.Locking.Distributed;
using OrchardCore.Modules;
using OrchardCore.Workflows.Helpers;
using OrchardCore.Workflows.Models;
using OrchardCore.Workflows.Services;
using OrchardCore.Workflows.Timers;

namespace OrchardCore.Workflows.Jobs;

/// <summary>
/// When a job run ends, resumes the workflow that waits for it, and triggers the <see cref="JobRunCompletedEvent"/>.
/// </summary>
public sealed class WorkflowJobRunHandler : IJobRunHandler
{
    private readonly IWorkflowManager _workflowManager;
    private readonly IDistributedLock _distributedLock;
    private readonly ILogger _logger;

    public WorkflowJobRunHandler(
        IWorkflowManager workflowManager,
        IDistributedLock distributedLock,
        ILogger<WorkflowJobRunHandler> logger)
    {
        _workflowManager = workflowManager;
        _distributedLock = distributedLock;
        _logger = logger;
    }

    public async Task CompletedAsync(JobRun run)
    {
        ArgumentNullException.ThrowIfNull(run);

        var input = new Dictionary<string, object> { [RunJobTask.RunKey] = ToDictionary(run) };

        if (run.Properties[JobWorkflowKeys.WaitForCompletion] is JsonValue wait && wait.TryGetValue<bool>(out var waits) && waits &&
            run.Properties[JobWorkflowKeys.WorkflowId]?.GetValue<string>() is { Length: > 0 } workflowId &&
            run.Properties[JobWorkflowKeys.ActivityId]?.GetValue<string>() is { Length: > 0 } activityId)
        {
            try
            {
                await ResumeWorkflowAsync(run, workflowId, activityId, input);
            }
            catch (Exception ex) when (!ex.IsFatal())
            {
                // The other workflows still get the event, such as when the one that waits was deleted.
                _logger.LogError(ex, "The workflow '{WorkflowId}' couldn't be resumed when the job run '{RunId}' ended.", workflowId, run.RunId);
            }
        }

        // The runs that only keep the workflows going don't trigger the event: a workflow that follows the runs of
        // every job would otherwise run for each of its own retries, and every minute with the timers.
        if (run.JobName is WorkflowRetryJob.Name or WorkflowTimerJob.Name)
        {
            return;
        }

        // The event is about a run, not about what a workflow instance is correlated to: it resumes every instance
        // that waits for it, whatever its correlation identifier.
        await _workflowManager.TriggerEventAsync(nameof(JobRunCompletedEvent), input, correlationId: null, isAlwaysCorrelated: true);
    }

    // Resumes the activity that waits for the run. The runs of parallel branches of an instance can end at the same time
    // on different servers: the instance is read, resumed and saved under its lock, in a scope of its own, so that the
    // one that comes next starts from what the previous one saved.
    private async Task ResumeWorkflowAsync(JobRun run, string workflowId, string activityId, Dictionary<string, object> input)
    {
        Workflow waiting = null;

        await ShellScope.UsingChildScopeAsync(async scope =>
        {
            waiting = await scope.ServiceProvider.GetRequiredService<IWorkflowStore>().GetAsync(workflowId);
        });

        if (FindActivity(waiting, activityId) is null)
        {
            return;
        }

        var (locker, locked) = await _distributedLock.TryAcquireWorkflowExclusiveLockAsync(waiting);

        if (!locked)
        {
            _logger.LogError("The workflow '{WorkflowId}' wasn't resumed when the job run '{RunId}' ended: another process holds its lock.", workflowId, run.RunId);

            return;
        }

        await using var acquiredLock = locker;

        await ShellScope.UsingChildScopeAsync(async scope =>
        {
            var workflow = await scope.ServiceProvider.GetRequiredService<IWorkflowStore>().GetAsync(workflowId);

            if (FindActivity(workflow, activityId) is { } activity)
            {
                await scope.ServiceProvider.GetRequiredService<IWorkflowManager>().ResumeWorkflowAsync(workflow, activity, input);
            }
        });
    }

    private static BlockingActivity FindActivity(Workflow workflow, string activityId)
    {
        return workflow?.BlockingActivities.FirstOrDefault(activity => activity.ActivityId == activityId);
    }

    private static Dictionary<string, object> ToDictionary(JobRun run)
    {
        return new(StringComparer.Ordinal)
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
        };
    }
}
