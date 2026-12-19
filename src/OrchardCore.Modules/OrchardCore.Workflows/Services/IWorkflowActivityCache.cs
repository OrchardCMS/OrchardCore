using OrchardCore.Workflows.Models;
using YesSql;

namespace OrchardCore.Workflows.Services;

/// <summary>
/// Caches which activity names are currently used as start activities on enabled workflow types
/// or as blocking activities on halted workflow instances, avoiding database queries when no
/// workflow can handle an event.
/// </summary>
public interface IWorkflowActivityCache
{
    /// <summary>
    /// Determines whether any enabled workflow type starts with the specified activity name,
    /// accounting for uncommitted changes in the current scope.
    /// </summary>
    /// <param name="session">The YesSql session used to refresh the cache when stale.</param>
    /// <param name="activityName">The activity name to check.</param>
    Task<bool> HasStartActivityAsync(ISession session, string activityName);

    /// <summary>
    /// Determines whether any halted workflow instance is blocked on the specified activity name,
    /// accounting for uncommitted additions in the current scope.
    /// </summary>
    /// <param name="session">The YesSql session used to refresh the cache when stale.</param>
    /// <param name="activityName">The activity name to check.</param>
    Task<bool> HasBlockingActivityAsync(ISession session, string activityName);

    /// <summary>
    /// Marks the start-activity cache as dirty for the current scope and schedules a tenant-wide
    /// cache invalidation when the transaction commits.
    /// </summary>
    Task InvalidateStartActivitiesAsync();

    /// <summary>
    /// Updates scope-local tracking and, when needed, schedules tenant-wide invalidation of the
    /// blocking-activity cache after a workflow instance is saved.
    /// </summary>
    /// <param name="workflow">The saved workflow instance.</param>
    /// <param name="isNew">Whether the workflow instance was newly inserted.</param>
    Task NotifyWorkflowSavedAsync(Workflow workflow, bool isNew);

    /// <summary>
    /// Schedules a tenant-wide invalidation of the blocking-activity cache when the transaction commits.
    /// </summary>
    Task InvalidateBlockingActivitiesAsync();
}
