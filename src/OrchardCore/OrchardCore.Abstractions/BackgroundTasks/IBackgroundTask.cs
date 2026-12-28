using OrchardCore.Localization;

namespace OrchardCore.BackgroundTasks;

/// <summary>
/// A task run in the background by each tenant, on the schedule of its <see cref="BackgroundTaskAttribute"/>.
/// </summary>
public interface IBackgroundTask
{
    /// <summary>
    /// Gets the untranslated display name of the task, translated when it is displayed, or <see langword="null"/>
    /// to use <see cref="BackgroundTaskAttribute.Title"/>, then a title built from the name of the type.
    /// </summary>
    static virtual LocalizationSource Title => null;

    /// <summary>
    /// Runs the task.
    /// </summary>
    /// <param name="serviceProvider">The service provider of the scope the task runs in.</param>
    /// <param name="cancellationToken">The token canceled when the task should stop.</param>
    Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken);
}
