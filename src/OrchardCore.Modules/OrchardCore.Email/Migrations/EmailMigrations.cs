using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Data.Migration;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Integrations;
using OrchardCore.Settings;

namespace OrchardCore.Email.Migrations;

public sealed class EmailMigrations : DataMigration
{
    private const string SmtpFeatureId = "OrchardCore.Email.Smtp";

    public static int Create()
    {
        // In version 2.0, the OrchardCore.Email.Smtp was split from OrchardCore.Email. To ensure we keep the change
        // backward compatible, we added this migration step to auto-enable the new SMTP feature for sites that use the
        // Email service and have SmtpSettings. The SMTP feature then moves these settings to an SMTP integration.
        ShellScope.AddDeferredTask(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();

            if (await featuresManager.IsFeatureEnabledAsync(SmtpFeatureId))
            {
                return;
            }

            var siteService = scope.ServiceProvider.GetRequiredService<ISiteService>();
            var smtpSettings = await siteService.GetSettingsAsync<SmtpSettings>();

            if (!string.IsNullOrEmpty(smtpSettings.DefaultSender))
            {
                var smtpFeature = (await featuresManager.GetAvailableFeaturesAsync())
                    .FirstOrDefault(feature => feature.Id == SmtpFeatureId);

                if (smtpFeature is not null)
                {
                    // Enable the SMTP feature, and the Integrations feature it depends on.
                    await featuresManager.EnableFeaturesAsync([smtpFeature], force: true);
                }
            }
        });

        return 2;
    }

    public static int UpdateFrom1()
    {
        // The email providers are configured as integrations, so the Integrations feature, which the Email feature
        // depends on, is enabled on the sites using the Email feature before.
        ShellScope.AddDeferredTask(scope => scope.ServiceProvider.EnsureIntegrationsFeatureEnabledAsync());

        return 2;
    }
}
