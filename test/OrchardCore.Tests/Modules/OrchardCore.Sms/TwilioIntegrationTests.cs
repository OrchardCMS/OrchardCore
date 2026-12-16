using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.Entities;
using OrchardCore.Environment.Shell;
using OrchardCore.Integrations;
using OrchardCore.Settings;
using OrchardCore.Sms;
using OrchardCore.Sms.Models;
using OrchardCore.Sms.Services;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Tests.Modules.OrchardCore.Integrations;

namespace OrchardCore.Tests.Modules.OrchardCore.Sms;

public class TwilioIntegrationTests
{
    [Fact]
    public async Task EnableSmsFeature_AfterDisablingIt_EnablesTheProviderOfItsIntegrationsAgain()
    {
        using var context = new SiteContext()
            .WithRecipe("SaaS");

        await context.InitializeAsync();
        await IntegrationTestHelper.EnableFeatureAsync(context, TwilioConstants.ProviderName);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var manager = scope.ServiceProvider.GetRequiredService<IIntegrationManager>();
            var integration = await manager.NewAsync(TwilioConstants.ProviderName);

            integration.Name = "Support line";
            integration.Put(new TwilioSettings { PhoneNumber = "+15555555555", AccountSID = "account-sid" });

            await manager.CreateAsync(integration);
        });

        // Disabling the SMS feature also disables the Twilio feature depending on it.
        await IntegrationTestHelper.DisableFeatureAsync(context, "OrchardCore.Sms");
        Assert.False(await IsFeatureEnabledAsync(context, TwilioConstants.ProviderName));

        await IntegrationTestHelper.EnableFeatureAsync(context, "OrchardCore.Sms");

        Assert.True(await IsFeatureEnabledAsync(context, TwilioConstants.ProviderName));
    }

    private static async Task<bool> IsFeatureEnabledAsync(SiteContext context, string featureId)
    {
        var enabled = false;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var features = await scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>().GetEnabledFeaturesAsync();

            enabled = features.Any(feature => feature.Id == featureId);
        });

        return enabled;
    }

    [Fact]
    public async Task CreateIntegration_RegistersSmsProviderWithoutReleasingTenant()
    {
        using var context = new SiteContext()
            .WithRecipe("SaaS");

        await context.InitializeAsync();
        await IntegrationTestHelper.EnableFeatureAsync(context, TwilioConstants.ProviderName);

        long shellContextTicks = 0;
        string integrationId = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            shellContextTicks = scope.ShellContext.UtcTicks;

            var protector = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector(TwilioSmsProvider.ProtectorName);
            var manager = scope.ServiceProvider.GetRequiredService<IIntegrationManager>();
            var integration = await manager.NewAsync(TwilioConstants.ProviderName);

            integration.Name = "Support line";
            integration.Put(new TwilioSettings
            {
                PhoneNumber = "+15555555555",
                AccountSID = "account-sid",
                AuthToken = protector.Protect("auth-token"),
            });

            await manager.CreateAsync(integration);

            integrationId = integration.Id;
        });

        await context.WaitForDeferredTasksAsync(CancellationToken.None);

        await context.UsingTenantScopeAsync(async scope =>
        {
            Assert.Equal(shellContextTicks, scope.ShellContext.UtcTicks);

            var providerOptions = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<SmsProviderOptions>>().CurrentValue;
            Assert.True(providerOptions.Providers[integrationId].IsEnabled);
            Assert.Equal("Support line", providerOptions.Providers[integrationId].DisplayName);

            // The first SMS integration becomes the default provider.
            var smsSettings = await scope.ServiceProvider.GetRequiredService<ISiteService>().GetSettingsAsync<SmsSettings>();
            Assert.Equal(integrationId, smsSettings.DefaultProviderName);

            var provider = await scope.ServiceProvider.GetRequiredService<ISmsProviderResolver>().GetAsync();

            Assert.IsType<TwilioSmsProvider>(provider);

            var options = await scope.ServiceProvider.GetRequiredService<TwilioOptionsFactory>()
                .CreateAsync(await scope.ServiceProvider.GetRequiredService<IIntegrationStore>().FindByIdAsync(integrationId));

            Assert.True(options.IsEnabled);
            Assert.Equal("auth-token", options.AuthToken);
        });
    }

    [Fact]
    public async Task EnableSms_LegacyTwilioSettings_MovesSettingsToIntegration()
    {
        using var context = new SiteContext()
            .WithRecipe("SaaS");

        await context.InitializeAsync();

        string protectedToken = null;

        // The Twilio settings and the default provider as they were kept before integrations.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var protector = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector(TwilioSmsProvider.ProtectorName);
            var siteService = scope.ServiceProvider.GetRequiredService<ISiteService>();
            var site = await siteService.LoadSiteSettingsAsync();

            protectedToken = protector.Protect("auth-token");

            site.Put(new TwilioSettings
            {
                IsEnabled = true,
                PhoneNumber = "+15555555555",
                AccountSID = "account-sid",
                AuthToken = protectedToken,
            });

            site.Put(new SmsSettings
            {
                DefaultProviderName = TwilioSmsProvider.TechnicalName,
            });

            await siteService.UpdateSiteSettingsAsync(site);
        });

        // Twilio used to be part of the SMS feature: enabling it enables the Twilio provider, which moves the settings.
        await IntegrationTestHelper.EnableFeatureAsync(context, SmsConstants.FeatureId);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            Assert.True(await featuresManager.IsFeatureEnabledAsync(TwilioConstants.ProviderName));

            var manager = scope.ServiceProvider.GetRequiredService<IIntegrationManager>();
            var integration = Assert.Single(await manager.GetByProviderAsync(TwilioConstants.ProviderName));

            Assert.Equal("Twilio", integration.Name);
            Assert.True(integration.IsEnabled);

            var settings = integration.GetOrCreate<TwilioSettings>();
            Assert.Equal("+15555555555", settings.PhoneNumber);
            Assert.Equal("account-sid", settings.AccountSID);
            Assert.Equal(protectedToken, settings.AuthToken);

            var smsSettings = await scope.ServiceProvider.GetRequiredService<ISiteService>().GetSettingsAsync<SmsSettings>();
            Assert.Equal(integration.Id, smsSettings.DefaultProviderName);
        });
    }
}
