using Microsoft.Extensions.Logging;
using OrchardCore.Jobs;
using OrchardCore.Jobs.Models;
using OrchardCore.Locking.Distributed;
using OrchardCore.Modules;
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

        if (WorkflowResumeJob.TryGetWaitingActivity(run, out var workflowId, out _))
        {
            await ResumeWorkflowAsync(run, workflowId);
        }

        // The runs that only keep the workflows going don't trigger the event: a workflow that follows the runs of
        // every job would otherwise run for each of its own retries, and every minute with the timers.
        if (run.JobName is WorkflowRetryJob.Name or WorkflowResumeJob.Name or WorkflowTimerJob.Name)
        {
            return;
        }

        // The event is about a run, not about what a workflow instance is correlated to: it resumes every instance
        // that waits for it, whatever its correlation identifier.
        await _workflowManager.TriggerEventAsync(nameof(JobRunCompletedEvent), WorkflowResumeJob.CreateInput(run), correlationId: null, isAlwaysCorrelated: true);
    }

    // The end of a run is only told once: when the workflow can't be resumed now, a run that is tried again resumes it.
    private async Task ResumeWorkflowAsync(JobRun run, string workflowId)
    {
        try
        {
            if (await WorkflowResumeJob.TryResumeAsync(_distributedLock, run))
            {
                return;
            }

            _logger.LogWarning("The workflow '{WorkflowId}' wasn't resumed when the job run '{RunId}' ended: another process holds its lock. It is tried again.", workflowId, run.RunId);
        }
        catch (Exception ex) when (!ex.IsFatal())
        {
            _logger.LogError(ex, "The workflow '{WorkflowId}' couldn't be resumed when the job run '{RunId}' ended. It is tried again.", workflowId, run.RunId);
        }

        try
        {
            await WorkflowResumeJob.QueueAsync(run);
        }
        catch (Exception ex) when (!ex.IsFatal())
        {
            // The other workflows still get the event.
            _logger.LogError(ex, "The resumption of the workflow '{WorkflowId}', which waits for the job run '{RunId}', couldn't be queued.", workflowId, run.RunId);
        }
    }
}
