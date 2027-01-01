using OrchardCore.Deployment;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Builders;
using OrchardCore.Environment.Shell.Descriptor.Models;
using OrchardCore.Recipes.Events;
using OrchardCore.Recipes.Services;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.Shell;

public class OptionalServiceRegistrationTests
{
    [Theory]
    [InlineData("OrchardCore.Recipes.Core", typeof(IRecipeStepHandler))]
    [InlineData("OrchardCore.Recipes.Core", typeof(IRecipeEventHandler))]
    [InlineData("OrchardCore.Recipes.Core", typeof(IRecipeEnvironmentProvider))]
    [InlineData("OrchardCore.Deployment", typeof(IDeploymentSource))]
    [InlineData("OrchardCore.Deployment", typeof(IDeploymentStepFactory))]
    [InlineData("OrchardCore.Deployment", typeof(IDeploymentTargetHandler))]
    public async Task ConfigureServices_ConsumingFeatureDisabled_DoesNotRegisterService(string featureId, Type serviceType)
    {
        await SiteContext.ShellHost.InitializeAsync();

        // Enable every feature, except the consuming one and those depending on it. This runs every startup that can run
        // without the consuming feature.
        var extensionManager = SiteContext.Site.Services.GetRequiredService<IExtensionManager>();
        var excludedIds = extensionManager.GetDependentFeatures(featureId).Select(feature => feature.Id).Append(featureId).ToHashSet();

        var descriptor = new ShellDescriptor
        {
            Features = extensionManager.GetFeatures()
                .Where(feature => !excludedIds.Contains(feature.Id))
                .Select(feature => new ShellFeature(feature.Id))
                .ToList(),
        };

        // The settings of the default tenant, as some features are only allowed on it.
        var settings = new ShellSettings(SiteContext.ShellHost.GetSettings(ShellSettings.DefaultShellName));

        await using var context = await SiteContext.Site.Services.GetRequiredService<IShellContextFactory>()
            .CreateDescribedContextAsync(settings, descriptor);

        Assert.False(
            context.ServiceProvider.GetRequiredService<IServiceProviderIsService>().IsService(serviceType),
            $"A module registers an '{serviceType.Name}' that nothing uses without '{featureId}'. Register it in a startup decorated with [RequireFeatures(\"{featureId}\")].");
    }
}
