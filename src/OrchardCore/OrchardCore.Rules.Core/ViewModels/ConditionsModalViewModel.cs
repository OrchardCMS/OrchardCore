using OrchardCore.DisplayManagement;

namespace OrchardCore.Rules.ViewModels;

/// <summary>
/// The model of the <c>ConditionsModal</c> shape, the dialog that adds a condition to a rule.
/// </summary>
public class ConditionsModalViewModel
{
    /// <summary>
    /// The thumbnails of the available conditions, by the names of their types.
    /// </summary>
    public IDictionary<string, Shape> Thumbnails { get; set; }
}
