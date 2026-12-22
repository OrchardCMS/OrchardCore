using Microsoft.Extensions.DependencyInjection;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Environment.Shell;
using OrchardCore.Integrations.Models;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.Modules.OrchardCore.Integrations;

public class IntegrationProviderFeaturesTests
{
    private const string SmtpProvider = "OrchardCore.Email.Smtp";
    private const string SmtpUI = "OrchardCore.Email.Smtp.UI";

    [Fact]
    public async Task EnablingTheTypeOfIntegrations_EnablesTheEditorOfTheProviderButNotTheProvider()
    {
        using var context = new SiteContext()
            .WithRecipe("SaaS");

        await context.InitializeAsync();

        await IntegrationTestHelper.EnableFeatureAsync(context, "OrchardCore.Email");

        await context.UsingTenantScopeAsync(async scope =>
        {
            var enabledFeatures = await GetEnabledFeatureIdsAsync(scope.ServiceProvider);

            Assert.Contains(SmtpUI, enabledFeatures);
            Assert.DoesNotContain(SmtpProvider, enabledFeatures);

            // The editor of the SMTP integrations is registered, so an SMTP integration can be configured.
            var drivers = scope.ServiceProvider.GetServices<IDisplayDriver<Integration>>();
            Assert.Contains(drivers, driver => driver.GetType().Name == "SmtpIntegrationDisplayDriver");
        });

        await IntegrationTestHelper.DisableFeatureAsync(context, "OrchardCore.Email");

        await context.UsingTenantScopeAsync(async scope =>
        {
            Assert.DoesNotContain(SmtpUI, await GetEnabledFeatureIdsAsync(scope.ServiceProvider));
        });
    }

    [Fact]
    public async Task EnablingTheProvider_KeepsTheEditorOfTheProvider()
    {
        using var context = new SiteContext()
            .WithRecipe("SaaS");

        await context.InitializeAsync();

        await IntegrationTestHelper.EnableFeatureAsync(context, SmtpProvider);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var enabledFeatures = await GetEnabledFeatureIdsAsync(scope.ServiceProvider);

            Assert.Contains(SmtpProvider, enabledFeatures);
            Assert.Contains(SmtpUI, enabledFeatures);
            Assert.Contains("OrchardCore.Email", enabledFeatures);
        });
    }

    private static async Task<string[]> GetEnabledFeatureIdsAsync(IServiceProvider services)
        => (await services.GetRequiredService<IShellFeaturesManager>().GetEnabledFeaturesAsync())
            .Select(feature => feature.Id)
            .ToArray();
}
