using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.Email;
using OrchardCore.Email.Azure;
using OrchardCore.Email.Azure.Services;
using OrchardCore.Email.Services;
using OrchardCore.Entities;
using OrchardCore.Integrations;
using OrchardCore.Settings;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Tests.Modules.OrchardCore.Integrations;

namespace OrchardCore.Tests.Modules.OrchardCore.Email.Azure;

public class AzureEmailIntegrationTests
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
            var protector = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector(AzureEmailConstants.ProtectorName);
            var siteService = scope.ServiceProvider.GetRequiredService<ISiteService>();
            var site = await siteService.LoadSiteSettingsAsync();

            protectedConnectionString = protector.Protect("endpoint=https://test.communication.azure.com/;accesskey=a2V5");

            site.Put(new AzureEmailSettings
            {
                IsEnabled = true,
                DefaultSender = "legacy@example.com",
                ConnectionString = protectedConnectionString,
            });

            site.Put(new EmailSettings
            {
                DefaultProviderName = AzureEmailProvider.TechnicalName,
            });

            await siteService.UpdateSiteSettingsAsync(site);
        });

        await IntegrationTestHelper.EnableFeatureAsync(context, AzureEmailConstants.ProviderName);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var manager = scope.ServiceProvider.GetRequiredService<IIntegrationManager>();
            var integration = Assert.Single(await manager.GetByProviderAsync(AzureEmailConstants.ProviderName));

            Assert.True(integration.IsEnabled);

            var settings = integration.GetOrCreate<AzureEmailSettings>();
            Assert.Equal("legacy@example.com", settings.DefaultSender);
            Assert.Equal(protectedConnectionString, settings.ConnectionString);

            var emailOptions = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<EmailOptions>>().CurrentValue;
            Assert.Equal(integration.Id, emailOptions.DefaultProviderName);

            var providerOptions = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<EmailProviderOptions>>().CurrentValue;
            Assert.True(providerOptions.Providers[integration.Id].IsEnabled);

            var provider = await scope.ServiceProvider.GetRequiredService<IEmailProviderResolver>().GetAsync();
            Assert.IsType<AzureEmailProvider>(provider);
        });
    }
}
