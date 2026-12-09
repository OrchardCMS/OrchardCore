using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Data.Migration;
using OrchardCore.Email.Azure.Services;
using OrchardCore.Entities;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Integrations;
using OrchardCore.Settings;

namespace OrchardCore.Email.Azure.Migrations;

/// <summary>
/// Moves the Azure Communication Services settings kept in the site settings, before email providers were
/// configured as integrations, to an integration, so that a site keeps sending email after the upgrade.
/// </summary>
public sealed class AzureEmailIntegrationMigrations : DataMigration
{
    public static int Create()
    {
        ShellScope.AddDeferredTask(async scope =>
        {
            var services = scope.ServiceProvider;

            await services.EnsureIntegrationsFeatureEnabledAsync();

            var integration = await services.CreateIntegrationFromSiteSettingsAsync<AzureEmailSettings>(
                AzureEmailConstants.ProviderName,
                "Azure Communication Services",
                settings => settings.IsEnabled
                    || !string.IsNullOrWhiteSpace(settings.DefaultSender)
                    || !string.IsNullOrWhiteSpace(settings.ConnectionString)
                    || !string.IsNullOrWhiteSpace(settings.ConnectionStringSecretName),
                settings => settings.IsEnabled,
                settings => settings.IsEnabled = false);

            if (integration is null)
            {
                return;
            }

            // The integration replaces the Azure provider of the site settings as the default email provider.
            var siteService = services.GetRequiredService<ISiteService>();
            var site = await siteService.LoadSiteSettingsAsync();
            var emailSettings = site.GetOrCreate<EmailSettings>();

            if (string.Equals(emailSettings.DefaultProviderName, AzureEmailProvider.TechnicalName, StringComparison.Ordinal)
                || (string.IsNullOrEmpty(emailSettings.DefaultProviderName) && integration.IsEnabled))
            {
                emailSettings.DefaultProviderName = integration.Id;
                site.Put(emailSettings);

                await siteService.UpdateSiteSettingsAsync(site);
            }
        });

        return 1;
    }
}
