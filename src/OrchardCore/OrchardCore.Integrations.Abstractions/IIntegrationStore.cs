using OrchardCore.Integrations.Models;

namespace OrchardCore.Integrations;

/// <summary>
/// Stores the integrations of a tenant.
/// </summary>
/// <remarks>
/// The integrations are kept in one cached document. The instances returned by the read methods are shared: don't
/// change them, use <see cref="Integration.Clone"/> or <see cref="IIntegrationManager"/> to get a copy to change.
/// This service can be used from singletons, such as options configurations.
/// </remarks>
public interface IIntegrationStore
{
    /// <summary>
    /// Gets all the integrations, from the cache. The instances must not be changed.
    /// </summary>
    Task<IReadOnlyCollection<Integration>> GetAllAsync();

    /// <summary>
    /// Gets an integration by identifier, from the cache, or <see langword="null"/> when none exists.
    /// The instance must not be changed.
    /// </summary>
    /// <param name="id">The identifier of the integration.</param>
    Task<Integration> FindByIdAsync(string id);

    /// <summary>
    /// Adds or replaces an integration.
    /// </summary>
    /// <param name="integration">The integration to save.</param>
    Task SaveAsync(Integration integration);

    /// <summary>
    /// Deletes an integration.
    /// </summary>
    /// <param name="id">The identifier of the integration.</param>
    /// <returns><see langword="true"/> when the integration existed and was deleted.</returns>
    Task<bool> DeleteAsync(string id);
}
