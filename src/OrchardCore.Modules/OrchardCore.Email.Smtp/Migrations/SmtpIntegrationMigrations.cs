using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Data.Migration;
using OrchardCore.Email.Smtp.Services;
using OrchardCore.Entities;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Integrations;
using OrchardCore.Settings;

namespace OrchardCore.Email.Smtp.Migrations;

/// <summary>
/// Moves the SMTP settings kept in the site settings, before SMTP servers were configured as integrations, to an
/// SMTP integration, so that a site keeps sending email after the upgrade.
/// </summary>
public sealed class SmtpIntegrationMigrations : DataMigration
{
    public static int Create()
    {
        ShellScope.AddDeferredTask(async scope =>
        {
            var services = scope.ServiceProvider;

            await services.EnsureIntegrationsFeatureEnabledAsync();

            var integration = await services.CreateIntegrationFromSiteSettingsAsync<SmtpSettings>(
                SmtpIntegrationConstants.ProviderName,
                "SMTP",
                IsConfigured,
                settings => settings.IsEnabled ?? true,
                settings => settings.IsEnabled = null);

            if (integration is null)
            {
                return;
            }

            // The integration replaces the SMTP provider of the site settings as the default email provider.
            var siteService = services.GetRequiredService<ISiteService>();
            var site = await siteService.LoadSiteSettingsAsync();
            var emailSettings = site.GetOrCreate<EmailSettings>();

            if (string.Equals(emailSettings.DefaultProviderName, SmtpEmailProvider.TechnicalName, StringComparison.Ordinal)
                || (string.IsNullOrEmpty(emailSettings.DefaultProviderName) && integration.IsEnabled))
            {
                emailSettings.DefaultProviderName = integration.Id;
                site.Put(emailSettings);

                await siteService.UpdateSiteSettingsAsync(site);
            }
        });

        return 1;
    }

    private static bool IsConfigured(SmtpSettings settings)
        => !string.IsNullOrWhiteSpace(settings.DefaultSender)
            || !string.IsNullOrWhiteSpace(settings.Host)
            || settings.IsEnabled == true;
}
