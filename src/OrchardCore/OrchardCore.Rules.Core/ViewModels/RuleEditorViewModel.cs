using Microsoft.AspNetCore.Routing;
using OrchardCore.DisplayManagement.Views;

namespace OrchardCore.Rules.ViewModels;

/// <summary>
/// The <c>RuleEditor</c> shape, which lists the conditions of a rule with the buttons adding, editing, deleting and
/// reordering them. The rule can be stored anywhere: the shape only links to the actions of the controller managing it.
/// </summary>
/// <remarks>
/// Render a <see cref="RuleConditionsModalViewModel"/> on the same page, outside of its form, for the buttons adding a
/// condition. A page can hold a single rule editor.
/// </remarks>
public class RuleEditorViewModel : ShapeViewModel
{
    public RuleEditorViewModel()
        : base("RuleEditor")
    {
    }

    /// <summary>
    /// Gets or sets the rule to edit.
    /// </summary>
    public Rule Rule { get; set; }

    /// <summary>
    /// Gets or sets the route values of the controller managing the rule: its <c>area</c> and <c>controller</c>, and the
    /// values identifying the rule. The controller has these actions, which also receive the listed parameters:
    /// <c>Create</c> (<c>type</c>, <c>conditionGroupId</c>), <c>Edit</c> (<c>conditionId</c>), <c>Delete</c>
    /// (<c>conditionId</c>) and <c>UpdateOrder</c> (<c>conditionId</c>, <c>toConditionId</c>, <c>toPosition</c>).
    /// </summary>
    public RouteValueDictionary RouteValues { get; set; }
}
