using Microsoft.Extensions.DependencyInjection;
using OrchardCore.BackgroundTasks;
using OrchardCore.Localization;
using OrchardCore.Workflows.Services;

namespace OrchardCore.Workflows.Timers;

[BackgroundTask(
    Schedule = "* * * * *",
    Description = "Triggers timed workflow events.")]
public sealed class TimerBackgroundTask : IBackgroundTask
{
    public static LocalizationSource Title { get; } = LocalizationSource.Create<TimerBackgroundTask>("Timed Workflow Starter");

    public Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        var workflowManager = serviceProvider.GetRequiredService<IWorkflowManager>();
        return workflowManager.TriggerEventAsync(TimerEvent.EventName, null, null, isExclusive: true, isAlwaysCorrelated: true);
    }
}
