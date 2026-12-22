using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Data.Migration;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Indexing.Core;

namespace OrchardCore.Indexing.DataMigrations;

internal sealed class WorkerFeatureMigrations : DataMigration
{
    public static int Create()
    {
        EnableWorkerFeature();

        return 2;
    }

    // In version 3.0, the 'Create' method didn't enable the feature, so the step runs again on the sites already upgraded.
    public static int UpdateFrom1()
    {
        EnableWorkerFeature();

        return 2;
    }

    private static void EnableWorkerFeature()
    {
        ShellScope.AddDeferredTask(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();

            if (await featuresManager.IsFeatureEnabledAsync(IndexingConstants.Feature.Worker))
            {
                return;
            }

            var shouldEnabled = await featuresManager.IsFeatureEnabledAsync("OrchardCore.Search.Elasticsearch.Worker")
                || await featuresManager.IsFeatureEnabledAsync("OrchardCore.Search.Lucene.Worker");

            if (!shouldEnabled)
            {
                return;
            }

            var workerFeature = (await featuresManager.GetAvailableFeaturesAsync())
                .Where(feature => feature.Id == IndexingConstants.Feature.Worker);

            // Without forcing it, the feature isn't enabled, as the features enabled by dependency only are considered missing.
            await featuresManager.EnableFeaturesAsync(workerFeature, force: true);
        });
    }
}
