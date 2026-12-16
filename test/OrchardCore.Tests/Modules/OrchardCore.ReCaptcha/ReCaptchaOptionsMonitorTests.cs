using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.Entities;
using OrchardCore.Integrations;
using OrchardCore.ReCaptcha;
using OrchardCore.ReCaptcha.Configuration;
using OrchardCore.Settings;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Tests.Modules.OrchardCore.Integrations;

namespace OrchardCore.Tests.Modules.OrchardCore.ReCaptcha;

public class ReCaptchaOptionsMonitorTests
{
    [Fact]
    public async Task SavingTheIntegration_ShouldRefreshReCaptchaOptionsWithoutReleasingTenant()
    {
        using var context = new SiteContext()
            .WithRecipe("SaaS");

        await context.InitializeAsync();

        await IntegrationTestHelper.EnableFeatureAsync(context, ReCaptchaIntegrationConstants.ProviderName);

        long shellContextTicks = 0;

        await context.UsingTenantScopeAsync(scope =>
        {
            shellContextTicks = scope.ShellContext.UtcTicks;

            var options = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<ReCaptchaSettings>>().CurrentValue;

            Assert.False(options.ConfigurationExists());

            return Task.CompletedTask;
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var integrationManager = scope.ServiceProvider.GetRequiredService<IIntegrationManager>();
            var protector = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector(ReCaptchaIntegrationConstants.ProtectorName);

            var integration = await integrationManager.NewAsync(ReCaptchaIntegrationConstants.ProviderName);
            integration.Name = "Google reCAPTCHA";
            integration.Put(new ReCaptchaSettings
            {
                SiteKey = "site-key",
                SecretKey = protector.Protect("secret-key"),
            });

            await integrationManager.CreateAsync(integration);
        });

        await context.WaitForDeferredTasksAsync(CancellationToken.None);

        await context.UsingTenantScopeAsync(scope =>
        {
            Assert.Equal(shellContextTicks, scope.ShellContext.UtcTicks);

            var options = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<ReCaptchaSettings>>().CurrentValue;

            Assert.True(options.ConfigurationExists());
            Assert.Equal("site-key", options.SiteKey);
            Assert.Equal("secret-key", options.SecretKey);

            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task EnablingTheProvider_MovesTheSiteSettingsToAnIntegration()
    {
        using var context = new SiteContext()
            .WithRecipe("SaaS");

        await context.InitializeAsync();

        // The reCAPTCHA settings used to be kept in the site settings.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var siteService = scope.ServiceProvider.GetRequiredService<ISiteService>();
            var site = await siteService.LoadSiteSettingsAsync();

            site.Put(new ReCaptchaSettings
            {
                SiteKey = "legacy-site-key",
                SecretKey = "legacy-secret-key",
            });

            await siteService.UpdateSiteSettingsAsync(site);
        });

        await IntegrationTestHelper.EnableFeatureAsync(context, ReCaptchaIntegrationConstants.ProviderName);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var integrationManager = scope.ServiceProvider.GetRequiredService<IIntegrationManager>();

            var integration = Assert.Single(await integrationManager.GetByProviderAsync(ReCaptchaIntegrationConstants.ProviderName));
            var settings = integration.GetOrCreate<ReCaptchaSettings>();

            Assert.True(integration.IsEnabled);
            Assert.Equal("legacy-site-key", settings.SiteKey);

            // The secret key is protected in the integration, and clear in the options.
            Assert.NotEqual("legacy-secret-key", settings.SecretKey);

            var options = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<ReCaptchaSettings>>().CurrentValue;

            Assert.Equal("legacy-site-key", options.SiteKey);
            Assert.Equal("legacy-secret-key", options.SecretKey);
        });
    }
}
