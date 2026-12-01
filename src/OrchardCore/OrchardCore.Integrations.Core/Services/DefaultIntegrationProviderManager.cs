using Microsoft.Extensions.Options;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;
using OrchardCore.Integrations.Models;

namespace OrchardCore.Integrations.Services;

/// <summary>
/// Lists the integration providers declared by the features of the application, keeping those whose type of
/// integrations is exposed by an enabled feature.
/// </summary>
public sealed class DefaultIntegrationProviderManager : IIntegrationProviderManager
{
    private readonly IExtensionManager _extensionManager;
    private readonly IShellFeaturesManager _shellFeaturesManager;
    private readonly IntegrationOptions _options;

    private IReadOnlyList<IntegrationProvider> _providers;

    public DefaultIntegrationProviderManager(
        IExtensionManager extensionManager,
        IShellFeaturesManager shellFeaturesManager,
        IOptions<IntegrationOptions> options)
    {
        _extensionManager = extensionManager;
        _shellFeaturesManager = shellFeaturesManager;
        _options = options.Value;
    }

    public async Task<IReadOnlyList<IntegrationProvider>> GetProvidersAsync()
    {
        if (_providers is not null)
        {
            return _providers;
        }

        var availableFeatures = (await _shellFeaturesManager.GetAvailableFeaturesAsync())
            .Select(feature => feature.Id)
            .ToHashSet(StringComparer.Ordinal);

        var enabledFeatures = (await _shellFeaturesManager.GetEnabledFeaturesAsync())
            .Select(feature => feature.Id)
            .ToHashSet(StringComparer.Ordinal);

        var providers = new List<IntegrationProvider>();

        foreach (var feature in _extensionManager.GetFeatures())
        {
            var declaration = feature.GetIntegrationProvider();

            if (declaration is null
                || !availableFeatures.Contains(feature.Id)
                || !_options.Types.TryGetValue(declaration.IntegrationType, out var type))
            {
                continue;
            }

            providers.Add(new IntegrationProvider
            {
                Name = feature.Id,
                DisplayName = feature.Name,
                Description = feature.Description,
                Icon = string.IsNullOrWhiteSpace(declaration.Icon) ? type.Icon : declaration.Icon,
                Type = type,
                Feature = feature,
                IsEnabled = enabledFeatures.Contains(feature.Id),
            });
        }

        return _providers = providers
            .OrderBy(provider => provider.Type.Position)
            .ThenBy(provider => provider.Type.DisplayName?.Value ?? provider.Type.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(provider => provider.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public async Task<IntegrationProvider> FindByNameAsync(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        var providers = await GetProvidersAsync();

        return providers.FirstOrDefault(provider => string.Equals(provider.Name, name, StringComparison.Ordinal));
    }

    public async Task EnableAsync(IntegrationProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);

        if (provider.IsEnabled)
        {
            return;
        }

        // The features the provider depends on are enabled with it.
        await _shellFeaturesManager.EnableFeaturesAsync([provider.Feature], force: true);

        _providers = null;
    }
}
