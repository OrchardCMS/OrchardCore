using OrchardCore.Localization.Data;
using OrchardCore.Workflows.Services;
using OrchardCore.Workflows.UserTasks.Activities;

namespace OrchardCore.Workflows.UserTasks.Services;

/// <summary>
/// Provides the actions of the <see cref="UserTaskEvent"/> activities of the workflow types, which are displayed as the
/// buttons of the content item editor and as the outcomes of the activity.
/// </summary>
public sealed class UserTaskActionsLocalizationDataProvider : ILocalizationDataProvider
{
    private readonly IWorkflowTypeStore _workflowTypeStore;
    private readonly IActivityLibrary _activityLibrary;

    public UserTaskActionsLocalizationDataProvider(
        IWorkflowTypeStore workflowTypeStore,
        IActivityLibrary activityLibrary)
    {
        _workflowTypeStore = workflowTypeStore;
        _activityLibrary = activityLibrary;
    }

    public async Task<IEnumerable<DataLocalizedString>> GetDescriptorsAsync()
    {
        var workflowTypes = await _workflowTypeStore.ListAsync();

        return workflowTypes
            .SelectMany(workflowType => workflowType.Activities)
            .Where(activity => activity.Name == nameof(UserTaskEvent))
            .SelectMany(activity => _activityLibrary.InstantiateActivity<UserTaskEvent>(nameof(UserTaskEvent), activity.Properties)?.Actions ?? [])
            .Where(action => !string.IsNullOrWhiteSpace(action))
            .Distinct(StringComparer.Ordinal)
            .Select(action => new DataLocalizedString(UserTaskEvent.ActionsDataLocalizationContext, action, string.Empty))
            .ToArray();
    }
}
