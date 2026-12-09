using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Data.Migration;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Integrations;
using OrchardCore.Settings;
using OrchardCore.Sms.Models;

namespace OrchardCore.Sms.Migrations;

/// <summary>
/// Keeps the Twilio configuration of a site when Twilio, which used to be part of the SMS feature, became an
/// integration provider of its own.
/// </summary>
public sealed class SmsMigrations : DataMigration
{
    public static int Create()
    {
        ShellScope.AddDeferredTask(async scope =>
        {
            var services = scope.ServiceProvider;

            // The SMS providers are configured as integrations, so the Integrations feature, which the SMS feature
            // depends on, is enabled on the sites using the SMS feature before.
            await services.EnsureIntegrationsFeatureEnabledAsync();

            var featuresManager = services.GetRequiredService<IShellFeaturesManager>();

            if (await featuresManager.IsFeatureEnabledAsync(TwilioConstants.ProviderName))
            {
                return;
            }

            var twilioSettings = await services.GetRequiredService<ISiteService>().GetSettingsAsync<TwilioSettings>();

            if (!twilioSettings.IsEnabled && string.IsNullOrWhiteSpace(twilioSettings.AccountSID))
            {
                return;
            }

            var twilioFeature = (await featuresManager.GetAvailableFeaturesAsync())
                .FirstOrDefault(feature => feature.Id == TwilioConstants.ProviderName);

            if (twilioFeature is not null)
            {
                // The Twilio feature then moves the Twilio settings to a Twilio integration.
                await featuresManager.EnableFeaturesAsync([twilioFeature], force: true);
            }
        });

        return 1;
    }
}
