using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.Email;
using OrchardCore.Email.Services;
using OrchardCore.Email.Smtp;
using OrchardCore.Email.Smtp.Services;
using OrchardCore.Entities;
using OrchardCore.Environment.Shell;
using OrchardCore.Integrations;
using OrchardCore.Settings;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Tests.Modules.OrchardCore.Integrations;

namespace OrchardCore.Tests.Modules.OrchardCore.Email.Smtp;

public class SmtpIntegrationTests
{
    [Fact]
    public void ConfiguredIntegration_WithoutDefaultProvider_IsTheDefaultEmailProvider()
    {
        // A tenant whose only SMTP server is in its configuration, and whose site settings have no default provider.
        var store = IntegrationStoreTests.CreateStore(new Dictionary<string, string>
        {
            ["Integrations:marketing:Name"] = "Marketing",
            ["Integrations:marketing:ProviderName"] = SmtpIntegrationConstants.ProviderName,
        });

        var providerOptions = new EmailProviderOptions();
        new SmtpProviderOptionsConfigurations(store, Options.Create(new DefaultSmtpOptions())).Configure(providerOptions);

        var providerOptionsMonitor = new Mock<IOptionsMonitor<EmailProviderOptions>>();
        providerOptionsMonitor.SetupGet(monitor => monitor.CurrentValue).Returns(providerOptions);

        var siteService = new Mock<ISiteService>();
        siteService.Setup(service => service.GetSiteSettingsAsync()).ReturnsAsync(new SiteSettings());

        var emailOptions = new EmailOptions();
        new EmailOptionsConfiguration(siteService.Object, providerOptionsMonitor.Object).Configure(emailOptions);

        Assert.Equal("marketing", emailOptions.DefaultProviderName);
    }

    [Fact]
    public async Task CreateIntegration_RegistersEmailProviderWithoutReleasingTenant()
    {
        using var context = new SiteContext()
            .WithRecipe("SaaS");

        await context.InitializeAsync();
        await IntegrationTestHelper.EnableFeatureAsync(context, SmtpIntegrationConstants.ProviderName);

        long shellContextTicks = 0;
        string integrationId = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            shellContextTicks = scope.ShellContext.UtcTicks;

            var manager = scope.ServiceProvider.GetRequiredService<IIntegrationManager>();
            var integration = await manager.NewAsync(SmtpIntegrationConstants.ProviderName);

            integration.Name = "Transactional";
            integration.Put(new SmtpSettings
            {
                DefaultSender = "admin@example.com",
                DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
                PickupDirectoryLocation = "Email",
            });

            Assert.True((await manager.ValidateAsync(integration)).Succeeded);

            await manager.CreateAsync(integration);

            integrationId = integration.Id;
        });

        await context.WaitForDeferredTasksAsync(CancellationToken.None);

        await context.UsingTenantScopeAsync(async scope =>
        {
            Assert.Equal(shellContextTicks, scope.ShellContext.UtcTicks);

            var providerOptions = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<EmailProviderOptions>>().CurrentValue;
            Assert.True(providerOptions.Providers[integrationId].IsEnabled);

            // The first email integration becomes the default provider.
            var emailOptions = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<EmailOptions>>().CurrentValue;
            Assert.Equal(integrationId, emailOptions.DefaultProviderName);

            var provider = await scope.ServiceProvider.GetRequiredService<IEmailProviderResolver>().GetAsync();

            Assert.IsType<SmtpEmailProvider>(provider);
            Assert.Equal("Transactional", provider.DisplayName.Value);
        });
    }

    [Fact]
    public async Task CreateIntegrations_SameProvider_RegistersOneEmailProviderPerIntegration()
    {
        using var context = new SiteContext()
            .WithRecipe("SaaS");

        await context.InitializeAsync();
        await IntegrationTestHelper.EnableFeatureAsync(context, SmtpIntegrationConstants.ProviderName);

        var ids = new List<string>();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var manager = scope.ServiceProvider.GetRequiredService<IIntegrationManager>();

            foreach (var name in new[] { "Transactional", "Marketing" })
            {
                var integration = await manager.NewAsync(SmtpIntegrationConstants.ProviderName);

                integration.Name = name;
                integration.Put(new SmtpSettings
                {
                    DefaultSender = $"{name.ToLowerInvariant()}@example.com",
                    DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
                    PickupDirectoryLocation = name,
                });

                await manager.CreateAsync(integration);

                ids.Add(integration.Id);
            }
        });

        await context.WaitForDeferredTasksAsync(CancellationToken.None);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var resolver = scope.ServiceProvider.GetRequiredService<IEmailProviderResolver>();

            Assert.Equal("Transactional", (await resolver.GetAsync(ids[0])).DisplayName.Value);
            Assert.Equal("Marketing", (await resolver.GetAsync(ids[1])).DisplayName.Value);
        });
    }

    [Fact]
    public async Task EnableFeature_LegacySiteSettings_MovesSettingsToIntegration()
    {
        using var context = new SiteContext()
            .WithRecipe("SaaS");

        await context.InitializeAsync();

        // The SMTP settings and the default provider as they were kept before integrations.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var siteService = scope.ServiceProvider.GetRequiredService<ISiteService>();
            var site = await siteService.LoadSiteSettingsAsync();

            site.Put(new SmtpSettings
            {
                IsEnabled = true,
                DefaultSender = "legacy@example.com",
                Host = "smtp.example.com",
                Port = 587,
            });

            site.Put(new EmailSettings
            {
                DefaultProviderName = SmtpEmailProvider.TechnicalName,
            });

            await siteService.UpdateSiteSettingsAsync(site);
        });

        await IntegrationTestHelper.EnableFeatureAsync(context, SmtpIntegrationConstants.ProviderName);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var manager = scope.ServiceProvider.GetRequiredService<IIntegrationManager>();
            var integration = Assert.Single(await manager.GetByProviderAsync(SmtpIntegrationConstants.ProviderName));

            Assert.Equal("SMTP", integration.Name);
            Assert.True(integration.IsEnabled);

            var settings = integration.GetOrCreate<SmtpSettings>();
            Assert.Equal("legacy@example.com", settings.DefaultSender);
            Assert.Equal("smtp.example.com", settings.Host);
            Assert.Equal(587, settings.Port);

            var emailSettings = await scope.ServiceProvider.GetRequiredService<ISiteService>().GetSettingsAsync<EmailSettings>();
            Assert.Equal(integration.Id, emailSettings.DefaultProviderName);

            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            Assert.True(await featuresManager.IsFeatureEnabledAsync(IntegrationConstants.FeatureId));
        });
    }
}
