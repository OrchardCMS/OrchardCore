using System.Text.Json.Nodes;
using OrchardCore.Infrastructure.Entities;
using OrchardCore.Integrations.Models;

namespace OrchardCore.Integrations;

/// <summary>
/// Creates, validates, updates and deletes integrations, invoking the <see cref="IIntegrationHandler"/> services.
/// </summary>
public interface IIntegrationManager
{
    /// <summary>
    /// Gets all the integrations, from the cache. The instances must not be changed.
    /// </summary>
    Task<IReadOnlyCollection<Integration>> GetAllAsync();

    /// <summary>
    /// Gets the integrations of a provider, from the cache. The instances must not be changed.
    /// </summary>
    /// <param name="providerName">The technical name of the provider.</param>
    Task<IEnumerable<Integration>> GetByProviderAsync(string providerName);

    /// <summary>
    /// Gets a copy of an integration that can be changed, or <see langword="null"/> when none exists.
    /// </summary>
    /// <param name="id">The identifier of the integration.</param>
    Task<Integration> FindByIdAsync(string id);

    /// <summary>
    /// Gets a copy of the integration with the given name, ignoring case, or <see langword="null"/> when none exists.
    /// </summary>
    /// <param name="name">The name of the integration.</param>
    Task<Integration> FindByNameAsync(string name);

    /// <summary>
    /// Initializes a new integration of a provider, without saving it.
    /// </summary>
    /// <param name="providerName">The technical name of the provider.</param>
    /// <param name="data">Optional data, e.g. from a recipe, to initialize the integration with.</param>
    Task<Integration> NewAsync(string providerName, JsonNode data = null);

    /// <summary>
    /// Validates an integration.
    /// </summary>
    /// <param name="integration">The integration to validate.</param>
    Task<ValidationResultDetails> ValidateAsync(Integration integration);

    /// <summary>
    /// Saves a new integration.
    /// </summary>
    /// <param name="integration">The integration to save.</param>
    Task CreateAsync(Integration integration);

    /// <summary>
    /// Saves the changes of an integration.
    /// </summary>
    /// <param name="integration">The integration to save.</param>
    /// <param name="data">Optional data, e.g. from a recipe, to update the integration with.</param>
    Task UpdateAsync(Integration integration, JsonNode data = null);

    /// <summary>
    /// Deletes an integration.
    /// </summary>
    /// <param name="integration">The integration to delete.</param>
    /// <returns><see langword="true"/> when the integration was deleted.</returns>
    Task<bool> DeleteAsync(Integration integration);
}
