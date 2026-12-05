using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.Entities;
using OrchardCore.Integrations;
using OrchardCore.Settings;
using OrchardCore.Sms;
using OrchardCore.Sms.Azure;
using OrchardCore.Sms.Azure.Models;
using OrchardCore.Sms.Azure.Services;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Tests.Modules.OrchardCore.Integrations;

namespace OrchardCore.Tests.Modules.OrchardCore.Sms.Azure;

public class AzureSmsIntegrationTests
{
    [Fact]
    public async Task EnableFeature_LegacySiteSettings_MovesSettingsToIntegration()
    {
        using var context = new SiteContext()
            .WithRecipe("SaaS");

        await context.InitializeAsync();

        string protectedConnectionString = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var protector = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector(AzureSmsConstants.ProtectorName);
            var siteService = scope.ServiceProvider.GetRequiredService<ISiteService>();
            var site = await siteService.LoadSiteSettingsAsync();

            protectedConnectionString = protector.Protect("endpoint=https://test.communication.azure.com/;accesskey=a2V5");

            site.Put(new AzureSmsSettings
            {
                IsEnabled = true,
                PhoneNumber = "+15555555555",
                ConnectionString = protectedConnectionString,
            });

            site.Put(new SmsSettings
            {
                DefaultProviderName = AzureSmsProvider.TechnicalName,
            });

            await siteService.UpdateSiteSettingsAsync(site);
        });

        await IntegrationTestHelper.EnableFeatureAsync(context, AzureSmsConstants.ProviderName);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var manager = scope.ServiceProvider.GetRequiredService<IIntegrationManager>();
            var integration = Assert.Single(await manager.GetByProviderAsync(AzureSmsConstants.ProviderName));

            Assert.True(integration.IsEnabled);
            Assert.Equal(protectedConnectionString, integration.GetOrCreate<AzureSmsSettings>().ConnectionString);

            var smsSettings = await scope.ServiceProvider.GetRequiredService<ISiteService>().GetSettingsAsync<SmsSettings>();
            Assert.Equal(integration.Id, smsSettings.DefaultProviderName);

            var providerOptions = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<SmsProviderOptions>>().CurrentValue;
            Assert.True(providerOptions.Providers[integration.Id].IsEnabled);

            var provider = await scope.ServiceProvider.GetRequiredService<ISmsProviderResolver>().GetAsync();
            Assert.IsType<AzureSmsProvider>(provider);
        });
    }
}
