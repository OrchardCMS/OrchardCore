using OrchardCore.Integrations.Models;

namespace OrchardCore.Integrations.ViewModels;

/// <summary>
/// An integration listed on the Integrations page, with its provider.
/// </summary>
public class IntegrationSummaryViewModel
{
    public Integration Integration { get; set; }

    /// <summary>
    /// Gets or sets the provider of the integration, or <see langword="null"/> when its feature can't be found or its
    /// type of integrations is no longer exposed.
    /// </summary>
    public IntegrationProvider Provider { get; set; }

    /// <summary>
    /// Gets or sets the types the integration is the default integration of.
    /// </summary>
    public IReadOnlyList<IntegrationTypeEntry> DefaultTypes { get; set; } = [];

    /// <summary>
    /// Gets or sets the types the integration can be made the default integration of: it's enabled, its provider is
    /// on, and these types have a default integration that isn't this one.
    /// </summary>
    public IReadOnlyList<IntegrationTypeEntry> DefaultCandidateTypes { get; set; } = [];

    /// <summary>
    /// Gets whether the integration is the default one of one of its types.
    /// </summary>
    public bool IsDefault
        => DefaultTypes.Count > 0;

    /// <summary>
    /// Gets whether the integration can be made the default one of one of its types.
    /// </summary>
    public bool CanBeDefault
        => DefaultCandidateTypes.Count > 0;
}
