using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using OrchardCore.ContentManagement.Workflows;
using OrchardCore.Localization;
using OrchardCore.Localization.Data;
using OrchardCore.Workflows.Abstractions.Models;
using OrchardCore.Workflows.Activities;
using OrchardCore.Workflows.Helpers;
using OrchardCore.Workflows.Models;

namespace OrchardCore.Workflows.UserTasks.Activities;

public class UserTaskEvent : EventActivity, IActivityProvidedValues, IActivityDescription
{
    /// <summary>
    /// The data localization context of the action names, which are entered by the user who designs the workflow.
    /// </summary>
    public const string ActionsDataLocalizationContext = "User Task Actions";

    private readonly IStringLocalizerFactory _localizerFactory;
    private readonly IDataLocalizer _dataLocalizer;
    protected readonly IStringLocalizer S;

    [Obsolete("Use the constructor that accepts an IDataLocalizer, so that the actions are translated with Data Localization.")]
    public UserTaskEvent(IStringLocalizerFactory localizerFactory, IStringLocalizer<UserTaskEvent> localizer)
    {
        _localizerFactory = localizerFactory;
        S = localizer;
    }

    [ActivatorUtilitiesConstructor]
    public UserTaskEvent(
        IStringLocalizerFactory localizerFactory,
        IStringLocalizer<UserTaskEvent> localizer,
        IDataLocalizer dataLocalizer)
    {
        _localizerFactory = localizerFactory;
        _dataLocalizer = dataLocalizer;
        S = localizer;
    }

    public override string Name => nameof(UserTaskEvent);
    public static LocalizationSource DisplayName { get; } = LocalizationSource.Create<UserTaskEvent>("User Task Event");

    public static LocalizationSource CategoryName => ActivityCategoryLocalizationSources.Content;

    public override LocalizedString DisplayText => _localizerFactory.Localize(DisplayName);
    public override LocalizedString Category => _localizerFactory.Localize(CategoryName);

    public IList<string> Actions
    {
        get => GetProperty(() => new List<string>());
        set => SetProperty(value);
    }

    public IList<string> Roles
    {
        get => GetProperty(() => new List<string>());
        set => SetProperty(value);
    }

    public override bool CanExecute(WorkflowExecutionContext workflowContext, ActivityContext activityContext)
    {
        var action = GetProvidedAction(workflowContext);
        return Actions.Contains(action);
    }

    public override IEnumerable<Outcome> GetPossibleOutcomes(WorkflowExecutionContext workflowContext, ActivityContext activityContext)
    {
        return Actions.SelectMany(action => Outcome(new LocalizedString(action, _dataLocalizer is null ? action : GetActionDisplayText(_dataLocalizer, action))));
    }

    /// <summary>
    /// Returns the display text of an action, translated with Data Localization.
    /// </summary>
    /// <param name="dataLocalizer">The data localizer.</param>
    /// <param name="action">The name of the action, as entered by the user who designs the workflow.</param>
    public static string GetActionDisplayText(IDataLocalizer dataLocalizer, string action)
    {
        ArgumentNullException.ThrowIfNull(dataLocalizer);

        if (string.IsNullOrEmpty(action))
        {
            return action;
        }

        return dataLocalizer[action, ActionsDataLocalizationContext].Value;
    }

    public override ActivityExecutionResult Resume(WorkflowExecutionContext workflowContext, ActivityContext activityContext)
    {
        var action = GetProvidedAction(workflowContext);

        return Outcome(action);
    }

    private static string GetProvidedAction(WorkflowExecutionContext workflowContext)
    {
        return (string)workflowContext.Input[ContentEventConstants.UserActionInputKey];
    }

    private static readonly ActivityProvidedValue[] s_providedValues =
    [
        new ActivityProvidedValue { Source = WorkflowValueSource.Input, Name = "UserAction", TypeName = "string", Description = LocalizationSource.Create<UserTaskEvent>("The action the user chose.") },
        new ActivityProvidedValue { Source = WorkflowValueSource.Input, Name = "ContentItem", TypeName = "contentItem", Description = LocalizationSource.Create<UserTaskEvent>("The content item the user acted on."), Members = WorkflowValueMembers.ContentItem },
        new ActivityProvidedValue { Source = WorkflowValueSource.Input, Name = "ContentEvent", TypeName = "object", Description = LocalizationSource.Create<UserTaskEvent>("The content event."), Members = WorkflowValueMembers.ContentEvent },
    ];

    public IEnumerable<ActivityProvidedValue> GetProvidedValues()
        => s_providedValues;
}
