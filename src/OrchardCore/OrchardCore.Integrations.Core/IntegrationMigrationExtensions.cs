using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Entities;
using OrchardCore.Environment.Shell;
using OrchardCore.Integrations.Models;
using OrchardCore.Settings;

namespace OrchardCore.Integrations;

/// <summary>
/// Helps the data migrations of providers that used to be configured in the site settings, before they offered
/// integrations, keep their configuration.
/// </summary>
public static class IntegrationMigrationExtensions
{
    /// <summary>
    /// Creates an integration from settings kept in the site settings, when they are configured and the provider has
    /// no integration yet. The site settings are left unchanged.
    /// </summary>
    /// <typeparam name="TSettings">The type of the settings, which the integration stores under the same name.</typeparam>
    /// <param name="services">The services of the tenant.</param>
    /// <param name="providerName">The technical name of the provider.</param>
    /// <param name="name">The name of the integration.</param>
    /// <param name="isConfigured">Whether the settings hold a configuration worth keeping.</param>
    /// <param name="isEnabled">Whether the integration created from the settings is enabled.</param>
    /// <param name="prepare">An optional action changing the settings before they are stored in the integration.</param>
    /// <returns>The integration that was created, or <see langword="null"/> when none was.</returns>
    public static async Task<Integration> CreateIntegrationFromSiteSettingsAsync<TSettings>(
        this IServiceProvider services,
        string providerName,
        string name,
        Func<TSettings, bool> isConfigured,
        Func<TSettings, bool> isEnabled,
        Action<TSettings> prepare = null)
        where TSettings : new()
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrEmpty(providerName);
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(isConfigured);
        ArgumentNullException.ThrowIfNull(isEnabled);

        var integrationManager = services.GetRequiredService<IIntegrationManager>();

        // The migration already ran, or integrations were created since: the site settings are no longer used.
        if ((await integrationManager.GetByProviderAsync(providerName)).Any())
        {
            return null;
        }

        var site = await services.GetRequiredService<ISiteService>().GetSiteSettingsAsync();

        if (!site.TryGet<TSettings>(out var settings) || settings is null || !isConfigured(settings))
        {
            return null;
        }

        var integration = await integrationManager.NewAsync(providerName);

        integration.Name = await GetUniqueNameAsync(integrationManager, name);
        integration.IsEnabled = isEnabled(settings);

        prepare?.Invoke(settings);

        integration.Put(settings);

        await integrationManager.CreateAsync(integration);

        return integration;
    }

    /// <summary>
    /// Enables the Integrations feature on the tenant, when a feature that now depends on it was enabled before.
    /// </summary>
    /// <param name="services">The services of the tenant.</param>
    public static async Task EnsureIntegrationsFeatureEnabledAsync(this IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);

        var featuresManager = services.GetRequiredService<IShellFeaturesManager>();

        if (await featuresManager.IsFeatureEnabledAsync(IntegrationConstants.FeatureId))
        {
            return;
        }

        var feature = (await featuresManager.GetAvailableFeaturesAsync())
            .FirstOrDefault(feature => feature.Id == IntegrationConstants.FeatureId);

        if (feature is not null)
        {
            await featuresManager.EnableFeaturesAsync([feature], force: true);
        }
    }

    private static async Task<string> GetUniqueNameAsync(IIntegrationManager integrationManager, string name)
    {
        var names = (await integrationManager.GetAllAsync())
            .Select(integration => integration.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!names.Contains(name))
        {
            return name;
        }

        for (var i = 2; ; i++)
        {
            var candidate = $"{name} {i}";

            if (!names.Contains(candidate))
            {
                return candidate;
            }
        }
    }
}
