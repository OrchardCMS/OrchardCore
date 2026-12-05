using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Data.Migration;
using OrchardCore.Entities;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Integrations;
using OrchardCore.Settings;
using OrchardCore.Sms.Azure.Models;
using OrchardCore.Sms.Azure.Services;

namespace OrchardCore.Sms.Azure.Migrations;

/// <summary>
/// Moves the Azure Communication Services settings kept in the site settings, before SMS providers were configured
/// as integrations, to an integration, so that a site keeps sending SMS messages after the upgrade.
/// </summary>
public sealed class AzureSmsIntegrationMigrations : DataMigration
{
    public static int Create()
    {
        ShellScope.AddDeferredTask(async scope =>
        {
            var services = scope.ServiceProvider;

            await services.EnsureIntegrationsFeatureEnabledAsync();

            var integration = await services.CreateIntegrationFromSiteSettingsAsync<AzureSmsSettings>(
                AzureSmsConstants.ProviderName,
                "Azure Communication Services SMS",
                settings => settings.IsEnabled
                    || !string.IsNullOrWhiteSpace(settings.PhoneNumber)
                    || !string.IsNullOrWhiteSpace(settings.ConnectionString)
                    || !string.IsNullOrWhiteSpace(settings.ConnectionStringSecretName),
                settings => settings.IsEnabled,
                settings => settings.IsEnabled = false);

            if (integration is null)
            {
                return;
            }

            // The integration replaces the Azure provider of the site settings as the default SMS provider.
            var siteService = services.GetRequiredService<ISiteService>();
            var site = await siteService.LoadSiteSettingsAsync();
            var smsSettings = site.GetOrCreate<SmsSettings>();

            if (string.Equals(smsSettings.DefaultProviderName, AzureSmsProvider.TechnicalName, StringComparison.Ordinal)
                || (string.IsNullOrEmpty(smsSettings.DefaultProviderName) && integration.IsEnabled))
            {
                smsSettings.DefaultProviderName = integration.Id;
                site.Put(smsSettings);

                await siteService.UpdateSiteSettingsAsync(site);
            }
        });

        return 1;
    }
}
