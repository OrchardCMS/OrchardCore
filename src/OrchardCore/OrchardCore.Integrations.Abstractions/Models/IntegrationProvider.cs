using OrchardCore.Environment.Extensions.Features;

namespace OrchardCore.Integrations.Models;

/// <summary>
/// Describes an integration provider, as declared by a feature with an
/// <see cref="OrchardCore.Modules.Manifest.IntegrationProviderAttribute"/>.
/// </summary>
public sealed class IntegrationProvider
{
    /// <summary>
    /// Gets or sets the technical name of the provider, which is the identifier of the feature declaring it.
    /// </summary>
    public string Name { get; init; }

    /// <summary>
    /// Gets or sets the name of the provider shown to users.
    /// </summary>
    public string DisplayName { get; init; }

    /// <summary>
    /// Gets or sets the description of the provider shown to users.
    /// </summary>
    public string Description { get; init; }

    /// <summary>
    /// Gets or sets the CSS classes of the icon of the provider.
    /// </summary>
    public string Icon { get; init; }

    /// <summary>
    /// Gets or sets the type of the integrations the provider offers.
    /// </summary>
    public IntegrationTypeEntry Type { get; init; }

    /// <summary>
    /// Gets or sets the feature declaring the provider.
    /// </summary>
    public IFeatureInfo Feature { get; init; }

    /// <summary>
    /// Gets or sets whether the feature declaring the provider is enabled on the current tenant.
    /// </summary>
    public bool IsEnabled { get; init; }
}
