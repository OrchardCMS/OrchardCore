using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Environment.Shell;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.Modules.OrchardCore.Integrations;

internal static class IntegrationTestHelper
{
    /// <summary>
    /// Enables features with their dependencies, then waits for the tenant to be reloaded and for the deferred tasks of
    /// the data migrations, which may enable other features and reload it again.
    /// </summary>
    public static async Task EnableFeatureAsync(SiteContext context, params string[] featureIds)
    {
        await context.UsingTenantScopeAsync(async scope =>
        {
            var shellFeaturesManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            var availableFeatures = await shellFeaturesManager.GetAvailableFeaturesAsync();
            var featuresToEnable = availableFeatures.Where(feature => featureIds.Contains(feature.Id));

            await shellFeaturesManager.EnableFeaturesAsync(featuresToEnable, force: true);
        });

        for (var i = 0; i < 3; i++)
        {
            await context.WaitForDeferredTasksAsync(CancellationToken.None);
        }
    }

    /// <summary>
    /// Disables features with the features depending on them, then waits for the tenant to be reloaded.
    /// </summary>
    public static async Task DisableFeatureAsync(SiteContext context, params string[] featureIds)
    {
        await context.UsingTenantScopeAsync(async scope =>
        {
            var shellFeaturesManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            var enabledFeatures = await shellFeaturesManager.GetEnabledFeaturesAsync();
            var featuresToDisable = enabledFeatures.Where(feature => featureIds.Contains(feature.Id));

            await shellFeaturesManager.DisableFeaturesAsync(featuresToDisable, force: true);
        });

        for (var i = 0; i < 3; i++)
        {
            await context.WaitForDeferredTasksAsync(CancellationToken.None);
        }
    }
}
