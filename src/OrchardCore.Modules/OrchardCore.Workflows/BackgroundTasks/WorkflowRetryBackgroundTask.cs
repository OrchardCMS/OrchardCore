using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrchardCore.BackgroundTasks;
using OrchardCore.Localization;
using OrchardCore.Modules;
using OrchardCore.Workflows.Services;

namespace OrchardCore.Workflows.BackgroundTasks;

/// <summary>
/// Runs the due retries of the tasks that faulted and are retried later by their retry policy. The task runs
/// atomically: on a farm, the node that acquires its distributed lock runs the retries, and the others skip the run.
/// </summary>
[BackgroundTask(
    Schedule = "* * * * *",
    Description = "Retries the workflow tasks that faulted, when their retry policy's delay is over.",
    LockTimeout = 3_000,
    LockExpiration = 300_000)]
public sealed class WorkflowRetryBackgroundTask : IBackgroundTask
{
    public static LocalizationSource Title { get; } = LocalizationSource.Create<WorkflowRetryBackgroundTask>("Workflow Retries");

    // The most instances retried in a run; the others are retried in the next runs.
    private const int BatchSize = 50;

    private readonly IClock _clock;
    private readonly ILogger _logger;

    public WorkflowRetryBackgroundTask(IClock clock, ILogger<WorkflowRetryBackgroundTask> logger)
    {
        _clock = clock;
        _logger = logger;
    }

    public async Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        var workflowStore = serviceProvider.GetRequiredService<IWorkflowStore>();
        var workflowManager = serviceProvider.GetRequiredService<IWorkflowManager>();

        foreach (var workflow in await workflowStore.ListDueRetriesAsync(_clock.UtcNow, BatchSize))
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            try
            {
                await workflowManager.RunDueRetryAsync(workflow);
            }
            catch (Exception ex) when (!ex.IsFatal())
            {
                _logger.LogError(ex, "The retry of the workflow '{WorkflowId}' failed.", workflow.WorkflowId);
            }
        }
    }
}
