namespace OrchardCore.DataLocalization.ViewModels;

/// <summary>
/// Represents a plural form of the edited culture.
/// </summary>
public class PluralFormViewModel
{
    /// <summary>
    /// The description of the counts selecting the form, in the UI culture.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Example counts selecting the form, in ascending order. Can be empty.
    /// </summary>
    public IReadOnlyList<int> Examples { get; set; } = [];
}
