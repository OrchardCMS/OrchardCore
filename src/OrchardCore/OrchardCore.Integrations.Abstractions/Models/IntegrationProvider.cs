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
    /// Gets or sets whether the provider can have several integrations. A provider that can't has one integration
    /// at most.
    /// </summary>
    public bool AllowMultipleInstances { get; init; }

    /// <summary>
    /// Gets or sets the types of the integrations the provider offers that are exposed by an enabled feature, in the
    /// order the provider declares them. An integration of the provider is an integration of each of them.
    /// </summary>
    public IReadOnlyList<IntegrationTypeEntry> Types { get; init; } = [];

    /// <summary>
    /// Gets or sets the feature declaring the provider.
    /// </summary>
    public IFeatureInfo Feature { get; init; }

    /// <summary>
    /// Gets or sets whether the feature declaring the provider is enabled on the current tenant.
    /// </summary>
    public bool IsEnabled { get; init; }

    /// <summary>
    /// Whether the provider offers integrations of a type exposed by an enabled feature.
    /// </summary>
    /// <param name="typeName">The technical name of the type, e.g. <c>Email</c>.</param>
    public bool HasType(string typeName)
        => Types.Any(type => string.Equals(type.Name, typeName, StringComparison.OrdinalIgnoreCase));
}
