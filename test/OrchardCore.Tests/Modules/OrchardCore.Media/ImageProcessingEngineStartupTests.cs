using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;
using OrchardCore.Media.ImageSharp.Services;
using OrchardCore.Media.NetVips.Services;
using OrchardCore.Media.Processing;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.Modules.OrchardCore.Media;

public sealed class ImageProcessingEngineStartupTests
{
    [Fact]
    public async Task UpdateFeatures_NetVips_ReplacesDefaultEngine()
    {
        using var context = new SiteContext();
        await context.InitializeAsync();

        await AssertEngineAsync<ImageSharpImageProcessingEngine>(context);

        await UpdateNetVipsFeatureAsync(context, (manager, feature) => manager.EnableFeaturesAsync([feature], force: true));
        await AssertEngineAsync<VipsImageProcessingEngine>(context);

        await UpdateNetVipsFeatureAsync(context, (manager, feature) => manager.DisableFeaturesAsync([feature], force: true));
        await AssertEngineAsync<ImageSharpImageProcessingEngine>(context);
    }

    private static Task AssertEngineAsync<TEngine>(SiteContext context)
        => context.UsingTenantScopeAsync(scope =>
        {
            Assert.IsType<TEngine>(Assert.Single(scope.ServiceProvider.GetServices<IImageProcessingEngine>()));

            return Task.CompletedTask;
        });

    private static async Task UpdateNetVipsFeatureAsync(SiteContext context, Func<IShellFeaturesManager, IFeatureInfo, Task> updateAsync)
    {
        await context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            var feature = Assert.Single(await featuresManager.GetAvailableFeaturesAsync(), feature => feature.Id == "OrchardCore.Media.NetVips");

            await updateAsync(featuresManager, feature);
        });

        await context.WaitForDeferredTasksAsync(TestContext.Current.CancellationToken);
    }
}
