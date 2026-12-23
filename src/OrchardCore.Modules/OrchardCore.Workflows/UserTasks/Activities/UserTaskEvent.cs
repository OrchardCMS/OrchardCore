using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using OrchardCore.ContentManagement.Workflows;
using OrchardCore.Workflows.Abstractions.Models;
using OrchardCore.Localization.Data;
using OrchardCore.Workflows.Activities;
using OrchardCore.Workflows.Models;

namespace OrchardCore.Workflows.UserTasks.Activities;

public class UserTaskEvent : EventActivity
{
    /// <summary>
    /// The data localization context of the action names, which are entered by the user who designs the workflow.
    /// </summary>
    public const string ActionsDataLocalizationContext = "User Task Actions";

    private readonly IDataLocalizer _dataLocalizer;
    protected readonly IStringLocalizer S;

    /// <summary>
    /// Initializes a new instance of the <see cref="UserTaskEvent"/> class, without translating the actions with Data Localization.
    /// </summary>
    /// <remarks>
    /// Kept for compatibility with 3.0.1. Use the constructor that accepts an <see cref="IDataLocalizer"/> instead.
    /// </remarks>
    public UserTaskEvent(IStringLocalizer<UserTaskEvent> localizer)
    {
        S = localizer;
    }

    [ActivatorUtilitiesConstructor]
    public UserTaskEvent(IStringLocalizer<UserTaskEvent> localizer, IDataLocalizer dataLocalizer)
    {
        S = localizer;
        _dataLocalizer = dataLocalizer;
    }

    public override string Name => nameof(UserTaskEvent);
    public override LocalizedString DisplayText => S["User Task Event"];
    public override LocalizedString Category => S["Content"];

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
        return Actions.Select(action => Outcome(new LocalizedString(action, _dataLocalizer is null ? action : GetActionDisplayText(_dataLocalizer, action))));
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
        return Outcomes(action);
    }

    private static string GetProvidedAction(WorkflowExecutionContext workflowContext)
    {
        return (string)workflowContext.Input[ContentEventConstants.UserActionInputKey];
    }
}
