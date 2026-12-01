using OrchardCore.Integrations.Models;

namespace OrchardCore.Integrations;

/// <summary>
/// Lists the integration providers available on the current tenant.
/// </summary>
public interface IIntegrationProviderManager
{
    /// <summary>
    /// Gets the providers whose type of integrations is exposed by an enabled feature, enabled or not.
    /// </summary>
    Task<IReadOnlyList<IntegrationProvider>> GetProvidersAsync();

    /// <summary>
    /// Gets a provider by technical name, or <see langword="null"/> when no available provider has this name.
    /// </summary>
    /// <param name="name">The technical name of the provider.</param>
    Task<IntegrationProvider> FindByNameAsync(string name);

    /// <summary>
    /// Enables the feature of a provider and the features it depends on, when it's not enabled yet. The tenant is
    /// reloaded at the end of the request.
    /// </summary>
    /// <param name="provider">The provider to enable.</param>
    Task EnableAsync(IntegrationProvider provider);
}
