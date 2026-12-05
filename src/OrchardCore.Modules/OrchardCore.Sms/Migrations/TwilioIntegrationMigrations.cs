using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Data.Migration;
using OrchardCore.Entities;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Integrations;
using OrchardCore.Modules;
using OrchardCore.Settings;
using OrchardCore.Sms.Models;
using OrchardCore.Sms.Services;

namespace OrchardCore.Sms.Migrations;

/// <summary>
/// Moves the Twilio settings kept in the site settings, before Twilio accounts were configured as integrations, to
/// a Twilio integration, so that a site keeps sending SMS messages after the upgrade.
/// </summary>
[Feature(TwilioConstants.ProviderName)]
public sealed class TwilioIntegrationMigrations : DataMigration
{
    public static int Create()
    {
        ShellScope.AddDeferredTask(async scope =>
        {
            var services = scope.ServiceProvider;

            var integration = await services.CreateIntegrationFromSiteSettingsAsync<TwilioSettings>(
                TwilioConstants.ProviderName,
                "Twilio",
                settings => settings.IsEnabled
                    || !string.IsNullOrWhiteSpace(settings.AccountSID)
                    || !string.IsNullOrWhiteSpace(settings.PhoneNumber),
                settings => settings.IsEnabled,
                settings => settings.IsEnabled = false);

            if (integration is null)
            {
                return;
            }

            // The integration replaces the Twilio provider of the site settings as the default SMS provider.
            var siteService = services.GetRequiredService<ISiteService>();
            var site = await siteService.LoadSiteSettingsAsync();
            var smsSettings = site.GetOrCreate<SmsSettings>();

            if (string.Equals(smsSettings.DefaultProviderName, TwilioSmsProvider.TechnicalName, StringComparison.Ordinal)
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
