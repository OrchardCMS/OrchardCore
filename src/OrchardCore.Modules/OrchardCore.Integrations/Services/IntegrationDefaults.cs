using OrchardCore.Integrations.Models;

namespace OrchardCore.Integrations.Services;

/// <summary>
/// Finds out which types of integrations an integration is the default one of, reading each default integration once
/// per request.
/// </summary>
internal sealed class IntegrationDefaults
{
    private readonly IEnumerable<IDefaultIntegrationStore> _defaultStores;
    private readonly Dictionary<string, string> _defaultIds = new(StringComparer.OrdinalIgnoreCase);

    public IntegrationDefaults(IEnumerable<IDefaultIntegrationStore> defaultStores)
    {
        _defaultStores = defaultStores;
    }

    /// <summary>
    /// Gets the types of a provider the integration is the default one of, and the ones it can be made the default
    /// one of: it's enabled, its provider is available and enabled, and the type has a default integration that isn't this one.
    /// </summary>
    /// <param name="provider">The provider of the integration, or <see langword="null"/> when it isn't available.</param>
    /// <param name="integration">The integration.</param>
    public async Task<(IReadOnlyList<IntegrationTypeEntry> DefaultTypes, IReadOnlyList<IntegrationTypeEntry> CandidateTypes)> GetTypesAsync(
        IntegrationProvider provider,
        Integration integration)
    {
        var defaultTypes = new List<IntegrationTypeEntry>();
        var candidateTypes = new List<IntegrationTypeEntry>();

        if (provider is null)
        {
            return (defaultTypes, candidateTypes);
        }

        // An integration is the default one of each of its types separately.
        foreach (var type in provider.Types)
        {
            var store = FindStore(type.Name);

            if (store is null)
            {
                continue;
            }

            if (string.Equals(await GetDefaultIdAsync(store), integration.Id, StringComparison.Ordinal))
            {
                defaultTypes.Add(type);
            }
            else if (integration.IsEnabled && provider.IsEnabled)
            {
                candidateTypes.Add(type);
            }
        }

        return (defaultTypes, candidateTypes);
    }

    /// <summary>
    /// Gets the store of the default integration of a type, or <see langword="null"/> when the type has none.
    /// </summary>
    /// <param name="typeName">The technical name of the type.</param>
    public IDefaultIntegrationStore FindStore(string typeName)
        => _defaultStores.FirstOrDefault(store => string.Equals(store.IntegrationType, typeName, StringComparison.OrdinalIgnoreCase));

    private async Task<string> GetDefaultIdAsync(IDefaultIntegrationStore store)
    {
        if (!_defaultIds.TryGetValue(store.IntegrationType, out var id))
        {
            _defaultIds[store.IntegrationType] = id = await store.GetDefaultIdAsync();
        }

        return id;
    }
}
