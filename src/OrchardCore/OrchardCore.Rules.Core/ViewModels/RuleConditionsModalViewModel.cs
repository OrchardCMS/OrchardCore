using Microsoft.AspNetCore.Routing;
using OrchardCore.DisplayManagement.Views;

namespace OrchardCore.Rules.ViewModels;

/// <summary>
/// The <c>RuleConditionsModal</c> shape, the dialog listing the types of conditions that can be added to the rule of the
/// <see cref="RuleEditorViewModel"/> of the page.
/// </summary>
public class RuleConditionsModalViewModel : ShapeViewModel
{
    public RuleConditionsModalViewModel()
        : base("RuleConditionsModal")
    {
    }

    /// <summary>
    /// Gets or sets the route values of the controller managing the rule, the same as
    /// <see cref="RuleEditorViewModel.RouteValues"/>.
    /// </summary>
    public RouteValueDictionary RouteValues { get; set; }
}
