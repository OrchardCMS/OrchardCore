using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.BackgroundTasks;
using OrchardCore.Documents;
using OrchardCore.Localization;
using OrchardCore.Modules;
using OrchardCore.Settings;
using OrchardCore.Workflows.Trimming.Models;

namespace OrchardCore.Workflows.Trimming.Services;

[BackgroundTask(
    Schedule = "0 0 * * *",
    Description = "Regularly deletes old workflow instances.",
    LockTimeout = 3_000,
    LockExpiration = 30_000
)]
public class WorkflowTrimmingBackgroundTask : IBackgroundTask
{
    public static LocalizationSource Title { get; } = LocalizationSource.Create<WorkflowTrimmingBackgroundTask>("Workflow Trimming Background Task");

    public async Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        var siteService = serviceProvider.GetRequiredService<ISiteService>();

        var workflowTrimmingSettings = await siteService.GetSettingsAsync<WorkflowTrimmingSettings>();
        if (workflowTrimmingSettings.Disabled)
        {
            return;
        }

        var logger = serviceProvider.GetRequiredService<ILogger<WorkflowTrimmingBackgroundTask>>();

        try
        {
            var clock = serviceProvider.GetRequiredService<IClock>();
            var workflowTrimmingManager = serviceProvider.GetRequiredService<IWorkflowTrimmingService>();
            var batchSize = serviceProvider.GetRequiredService<IOptions<WorkflowTrimmingOptions>>().Value.BatchSize;

            logger.LogDebug("Starting trimming Workflow instances.");

            var trimmedCount = await workflowTrimmingManager.TrimWorkflowInstancesAsync(
                TimeSpan.FromDays(workflowTrimmingSettings.RetentionDays),
                batchSize
            );

            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug("Trimmed {TrimmedCount} workflow instances.", trimmedCount);
            }

            var workflowTrimmingSateDocumentManager = serviceProvider.GetRequiredService<IDocumentManager<WorkflowTrimmingState>>();
            var workflowTrimmingState = await workflowTrimmingSateDocumentManager.GetOrCreateMutableAsync();
            workflowTrimmingState.LastRunUtc = clock.UtcNow;
            await workflowTrimmingSateDocumentManager.UpdateAsync(workflowTrimmingState);
        }
        catch (Exception ex) when (!ex.IsFatal())
        {
            logger.LogError(ex, "Error while trimming workflow instances.");
        }
    }
}
