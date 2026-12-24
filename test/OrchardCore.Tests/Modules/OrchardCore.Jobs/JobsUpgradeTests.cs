using Microsoft.Data.Sqlite;
using OrchardCore.Data.Migration;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Descriptor;
using OrchardCore.Jobs;
using OrchardCore.Jobs.Indexes;
using OrchardCore.Jobs.Models;
using YesSql;
using YesSql.Sql;
using ISession = YesSql.ISession;

namespace OrchardCore.Tests.Modules.OrchardCore.Jobs;

public sealed class JobsUpgradeTests
{
    private const string JobsFeatureId = "OrchardCore.Jobs";

    [Fact]
    public async Task Upgrade_FeatureEnabledBeforeItDependedOnJobs_LoadsJobsAndRunsItsMigration()
    {
        // Arrange: a site upgraded from a version without the Jobs feature, whose features enabled then, such as
        // Publish Later, depend on it now. Jobs is not in the features of the tenant, and has no tables.
        using var context = await JobsTestSite.CreateAsync("OrchardCore.PublishLater");

        await context.UsingTenantScopeAsync(async scope =>
        {
            var store = scope.ServiceProvider.GetRequiredService<IStore>();
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            var migrationManager = (DataMigrationManager)scope.ServiceProvider.GetRequiredService<IDataMigrationManager>();
            await migrationManager.Uninstall(JobsFeatureId);
            await session.SaveAsync(await migrationManager.GetDataMigrationRecordAsync());

            var schemaBuilder = new SchemaBuilder(store.Configuration, await session.BeginTransactionAsync());

            await schemaBuilder.DropMapIndexTableAsync<JobRunIndex>(JobRun.Collection);
            await schemaBuilder.DropMapIndexTableAsync<JobScheduleIndex>(JobRun.Collection);
            await schemaBuilder.DropTableAsync(store.Configuration.TableNameConvention.GetDocumentTable(JobRun.Collection));

            var descriptorManager = scope.ServiceProvider.GetRequiredService<IShellDescriptorManager>();
            var descriptor = await descriptorManager.GetShellDescriptorAsync();

            await descriptorManager.UpdateShellDescriptorAsync(descriptor.SerialNumber, descriptor.Features.Where(feature => feature.Id != JobsFeatureId).ToList());
        });

        // Act: the tenant is loaded again, as after the upgrade, which runs the migrations of its features.
        IEnumerable<string> enabledFeatures = null;
        IEnumerable<string> featuresToUpdate = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            enabledFeatures = (await scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>().GetEnabledFeaturesAsync()).Select(feature => feature.Id).ToList();
            featuresToUpdate = await scope.ServiceProvider.GetRequiredService<IDataMigrationManager>().GetFeaturesThatNeedUpdateAsync();

            // The connections pooled before keep the schema they read, without the tables created since.
            if (await scope.ServiceProvider.GetRequiredService<ISession>().CreateConnectionAsync() is SqliteConnection connection)
            {
                SqliteConnection.ClearPool(connection);
            }
        });

        var key = Guid.NewGuid().ToString("n");
        string runId = null;
        await context.UsingTenantScopeAsync(async scope => runId = (await scope.ServiceProvider.GetRequiredService<IJobManager>().EnqueueAsync<TestJob>(new TestJobParameters { Key = key })).RunId);
        var run = await JobsTestSite.WaitForRunAsync(context, runId);

        // Assert
        Assert.Contains(JobsFeatureId, enabledFeatures);
        Assert.DoesNotContain(JobsFeatureId, featuresToUpdate);
        Assert.True(run.Status == JobRunStatus.Succeeded, run.Error);
        Assert.Equal(1, TestJob.GetState(key).Executions);
    }
}
