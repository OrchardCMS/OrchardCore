using OrchardCore.Integrations.Models;

namespace OrchardCore.Integrations.ViewModels;

/// <summary>
/// A provider listed on the Integrations page, with the integrations it holds the default of.
/// </summary>
public class IntegrationProviderEntrySummaryViewModel
{
    public IntegrationProviderEntry Entry { get; set; }

    /// <summary>
    /// Gets or sets the types one of the integrations of the provider is the default integration of.
    /// </summary>
    public IReadOnlyList<IntegrationTypeEntry> DefaultTypes { get; set; } = [];

    /// <summary>
    /// Gets or sets the types the single integration of the provider can be made the default integration of.
    /// </summary>
    public IReadOnlyList<IntegrationTypeEntry> DefaultCandidateTypes { get; set; } = [];

    /// <summary>
    /// Gets whether one of the integrations of the provider is the default one of one of its types.
    /// </summary>
    public bool IsDefault
        => DefaultTypes.Count > 0;
}
