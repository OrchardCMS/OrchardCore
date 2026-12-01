using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Integrations.Services;
using OrchardCore.Modules;

namespace OrchardCore.Integrations;

/// <summary>
/// Keeps the providers of the integrations enabled, so that the integrations work without enabling any feature by hand.
/// </summary>
/// <remarks>
/// The providers of the integrations defined in the configuration of the tenant are enabled with the features they
/// depend on. The providers of the enabled integrations stored in the tenant are enabled again when their type of
/// integrations is available, as disabling the feature exposing a type, such as SMS, also disables its providers.
/// </remarks>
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
        var configuredProviderNames = _configurationReader.GetIntegrations().Values
            .Select(integration => integration.ProviderName)
            .ToHashSet(StringComparer.Ordinal);

        // The features are enabled once the tenant is activated, which reloads it.
        ShellScope.AddDeferredTask(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            var integrationStore = scope.ServiceProvider.GetRequiredService<IIntegrationStore>();
            var providerManager = scope.ServiceProvider.GetRequiredService<IIntegrationProviderManager>();

            var enabledFeatures = (await featuresManager.GetEnabledFeaturesAsync())
                .Select(feature => feature.Id)
                .ToHashSet(StringComparer.Ordinal);

            var availableFeatures = (await featuresManager.GetAvailableFeaturesAsync()).ToArray();

            var featuresToEnable = new List<IFeatureInfo>();

            foreach (var providerName in configuredProviderNames)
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

            // A provider is listed while the feature exposing its type of integrations is enabled.
            var storedProviderNames = (await integrationStore.GetAllAsync())
                .Where(integration => !integration.IsReadOnly && integration.IsEnabled)
                .Select(integration => integration.ProviderName)
                .ToHashSet(StringComparer.Ordinal);

            foreach (var provider in await providerManager.GetProvidersAsync())
            {
                if (!provider.IsEnabled
                    && storedProviderNames.Contains(provider.Name)
                    && !featuresToEnable.Any(feature => feature.Id == provider.Name))
                {
                    featuresToEnable.Add(provider.Feature);
                }
            }

            if (featuresToEnable.Count > 0)
            {
                await featuresManager.EnableFeaturesAsync(featuresToEnable, force: true);
            }
        });

        return Task.CompletedTask;
    }
}
