namespace OrchardCore.Integrations.Models;

/// <summary>
/// A provider listed on the Integrations page, with its integrations: the page shows one row per provider that has
/// at least one integration.
/// </summary>
public sealed class IntegrationProviderEntry
{
    /// <summary>
    /// Gets or sets the technical name of the provider.
    /// </summary>
    public string ProviderName { get; init; }

    /// <summary>
    /// Gets or sets the provider, or <see langword="null"/> when its feature can't be found or its type of
    /// integrations is no longer exposed.
    /// </summary>
    public IntegrationProvider Provider { get; init; }

    /// <summary>
    /// Gets or sets the integrations of the provider, sorted by name.
    /// </summary>
    public IReadOnlyList<Integration> Integrations { get; init; } = [];

    /// <summary>
    /// Gets the name of the provider shown to users.
    /// </summary>
    public string DisplayName
        => Provider?.DisplayName ?? ProviderName;

    /// <summary>
    /// Gets whether the provider is managed from the page listing its integrations: it can have several integrations,
    /// or it has several ones, created before it only allowed one.
    /// </summary>
    public bool HasInstances
        => Provider?.AllowMultipleInstances == true || Integrations.Count > 1;

    /// <summary>
    /// Gets the single integration of a provider that isn't managed from the page listing its integrations.
    /// </summary>
    public Integration Single
        => HasInstances || Integrations.Count == 0 ? null : Integrations[0];
}
