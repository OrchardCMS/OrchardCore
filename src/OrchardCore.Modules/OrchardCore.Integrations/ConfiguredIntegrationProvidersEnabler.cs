using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Integrations.Services;
using OrchardCore.Modules;

namespace OrchardCore.Integrations;

/// <summary>
/// Enables the providers of the integrations defined in the configuration of the tenant, so that these integrations
/// work without enabling any feature by hand.
/// </summary>
internal sealed class ConfiguredIntegrationProvidersEnabler : ModularTenantEvents
{
    private readonly IntegrationConfigurationReader _configurationReader;
    private readonly ILogger _logger;

    public ConfiguredIntegrationProvidersEnabler(
        IntegrationConfigurationReader configurationReader,
        ILogger<ConfiguredIntegrationProvidersEnabler> logger)
    {
        _configurationReader = configurationReader;
        _logger = logger;
    }

    public override Task ActivatedAsync()
    {
        var providerNames = _configurationReader.GetIntegrations().Values
            .Select(integration => integration.ProviderName)
            .ToHashSet(StringComparer.Ordinal);

        if (providerNames.Count == 0)
        {
            return Task.CompletedTask;
        }

        // The features are enabled once the tenant is activated, which reloads it.
        ShellScope.AddDeferredTask(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();

            var enabledFeatures = (await featuresManager.GetEnabledFeaturesAsync())
                .Select(feature => feature.Id)
                .ToHashSet(StringComparer.Ordinal);

            var availableFeatures = (await featuresManager.GetAvailableFeaturesAsync()).ToArray();

            var featuresToEnable = new List<IFeatureInfo>();

            foreach (var providerName in providerNames)
            {
                if (enabledFeatures.Contains(providerName))
                {
                    continue;
                }

                var feature = availableFeatures.FirstOrDefault(feature => feature.Id == providerName && feature.IsIntegrationProvider());

                if (feature is null)
                {
                    _logger.LogWarning("The integration provider '{ProviderName}' used in the configuration of the tenant can't be found.", providerName);

                    continue;
                }

                featuresToEnable.Add(feature);
            }

            if (featuresToEnable.Count > 0)
            {
                await featuresManager.EnableFeaturesAsync(featuresToEnable, force: true);
            }
        });

        return Task.CompletedTask;
    }
}
