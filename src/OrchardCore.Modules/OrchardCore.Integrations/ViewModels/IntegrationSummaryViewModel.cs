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
    /// Gets or sets whether the integration is the default one of its type.
    /// </summary>
    public bool IsDefault { get; set; }

    /// <summary>
    /// Gets or sets whether the integration can be made the default one of its type: it's enabled, its provider is on,
    /// and its type has a default integration.
    /// </summary>
    public bool CanBeDefault { get; set; }
}
