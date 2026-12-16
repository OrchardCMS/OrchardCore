using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Data.Migration;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Integrations;
using OrchardCore.ReCaptcha.Configuration;

namespace OrchardCore.ReCaptcha.Migrations;

/// <summary>
/// Moves the reCAPTCHA settings kept in the site settings, before Google reCAPTCHA was configured as an integration, to
/// an enabled reCAPTCHA integration, so that the forms of a site stay protected after the upgrade.
/// </summary>
public sealed class ReCaptchaIntegrationMigrations : DataMigration
{
    public static int Create()
    {
        ShellScope.AddDeferredTask(async scope =>
        {
            var services = scope.ServiceProvider;

            // The provider now depends on the Integrations feature, which is enabled on the sites using it before.
            await services.EnsureIntegrationsFeatureEnabledAsync();

            var protector = services.GetRequiredService<IDataProtectionProvider>().CreateProtector(ReCaptchaIntegrationConstants.ProtectorName);

            // The site settings kept the secret key in clear text, while the integration keeps it protected.
            await services.CreateIntegrationFromSiteSettingsAsync<ReCaptchaSettings>(
                ReCaptchaIntegrationConstants.ProviderName,
                "Google reCAPTCHA",
                settings => !string.IsNullOrWhiteSpace(settings.SiteKey) || !string.IsNullOrWhiteSpace(settings.SecretKey),
                settings => true,
                settings =>
                {
                    if (!string.IsNullOrWhiteSpace(settings.SecretKey))
                    {
                        settings.SecretKey = protector.Protect(settings.SecretKey.Trim());
                    }
                });
        });

        return 1;
    }
}
