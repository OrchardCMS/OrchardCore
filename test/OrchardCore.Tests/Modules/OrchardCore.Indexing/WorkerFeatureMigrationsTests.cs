using OrchardCore.Data.Migration.Records;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Indexing.Core;
using OrchardCore.Tests.Apis.Context;
using ISession = YesSql.ISession;

namespace OrchardCore.Tests.Modules.OrchardCore.Indexing;

public class WorkerFeatureMigrationsTests
{
    private const string MigrationClass = "OrchardCore.Indexing.DataMigrations.WorkerFeatureMigrations";

    // A site upgraded from 2.x has no record of the migration, while a site already upgraded to 3.0 has it at version 1.
    [Theory]
    [InlineData("OrchardCore.Search.Lucene.Worker", null)]
    [InlineData("OrchardCore.Search.Lucene.Worker", 1)]
    [InlineData("OrchardCore.Search.Elasticsearch.Worker", null)]
    public async Task Migrate_LegacyWorkerEnabled_EnablesIndexingWorker(string legacyWorkerId, int? recordedVersion)
    {
        using var context = await CreateSiteAsync(legacyWorkerId);

        await RestartWithMigrationVersionAsync(context, recordedVersion);

        Assert.True(await IsIndexingWorkerEnabledAsync(context));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    public async Task Migrate_LegacyWorkerDisabled_DoesNotEnableIndexingWorker(int? recordedVersion)
    {
        using var context = await CreateSiteAsync("OrchardCore.Search.Lucene");

        await RestartWithMigrationVersionAsync(context, recordedVersion);

        Assert.False(await IsIndexingWorkerEnabledAsync(context));
    }

    private static async Task<SiteContext> CreateSiteAsync(string featureId)
    {
        var context = new SiteContext()
            .WithRecipe("Minimal");

        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            var features = (await featuresManager.GetAvailableFeaturesAsync()).Where(feature => feature.Id == featureId);

            await featuresManager.EnableFeaturesAsync(features, force: true);
        });

        await context.WaitForDeferredTasksAsync(TestContext.Current.CancellationToken);

        // The migration already ran when the feature was enabled, so go back to the state of a site before its upgrade.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();

            await featuresManager.DisableFeaturesAsync(IndexingConstants.Feature.Worker);
        });

        await context.WaitForDeferredTasksAsync(TestContext.Current.CancellationToken);

        Assert.False(await IsIndexingWorkerEnabledAsync(context));

        return context;
    }

    // Restarts the tenant, which runs the migrations that are out of date.
    private static async Task RestartWithMigrationVersionAsync(SiteContext context, int? version)
    {
        ShellSettings shellSettings = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            shellSettings = scope.ShellContext.Settings;

            var session = scope.ServiceProvider.GetRequiredService<ISession>();
            var record = await session.Query<DataMigrationRecord>().FirstOrDefaultAsync(TestContext.Current.CancellationToken);

            var migration = Assert.Single(record.DataMigrations, migration => migration.DataMigrationClass == MigrationClass);

            if (version.HasValue)
            {
                migration.Version = version;
            }
            else
            {
                record.DataMigrations.Remove(migration);
            }

            await session.SaveAsync(record);
        });

        await SiteContext.ShellHost.ReleaseShellContextAsync(shellSettings);

        await context.UsingTenantScopeAsync(_ => Task.CompletedTask);
        await context.WaitForDeferredTasksAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<bool> IsIndexingWorkerEnabledAsync(SiteContext context)
    {
        var isEnabled = false;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();

            isEnabled = await featuresManager.IsFeatureEnabledAsync(IndexingConstants.Feature.Worker);
        });

        return isEnabled;
    }
}
