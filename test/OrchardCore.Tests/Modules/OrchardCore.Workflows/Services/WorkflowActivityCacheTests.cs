using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using OrchardCore.Data.Documents;
using OrchardCore.Environment.Shell;
using OrchardCore.Settings;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Workflows.Models;
using OrchardCore.Workflows.Services;
using OrchardCore.Workflows.Trimming.Models;
using OrchardCore.Workflows.Trimming.Services;
using YesSql;
using ISession = YesSql.ISession;

namespace OrchardCore.Tests.Modules.OrchardCore.Workflows.Services;

public sealed class WorkflowActivityCacheTests
{
    private const string StartActivity = "TestStartEvent";
    private const string BlockingActivity = "TestBlockingEvent";
    private const string UnusedActivity = "TestUnusedEvent";

    [Fact]
    public async Task HasStartActivityAsync_WhenWorkflowTypeCreatedDisabledUpdatedAndDeleted_StaysAccurate()
    {
        using var context = await CreateWorkflowsSiteAsync();
        var workflowTypeId = string.Empty;

        // Warm cache on an empty tenant.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var cache = scope.ServiceProvider.GetRequiredService<IWorkflowActivityCache>();
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            Assert.False(await cache.HasStartActivityAsync(session, StartActivity));
            Assert.False(await cache.HasStartActivityAsync(session, UnusedActivity));
        });

        // Create an enabled workflow type; visible in the same uncommitted scope and in subsequent scopes.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var cache = scope.ServiceProvider.GetRequiredService<IWorkflowActivityCache>();
            var typeStore = scope.ServiceProvider.GetRequiredService<IWorkflowTypeStore>();
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            var workflowType = NewWorkflowType("start-test", isEnabled: true, StartActivity);
            workflowTypeId = workflowType.WorkflowTypeId;

            await typeStore.SaveAsync(workflowType);

            Assert.True(await cache.HasStartActivityAsync(session, StartActivity));
            Assert.Single(await typeStore.GetByStartActivityAsync(StartActivity));
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var cache = scope.ServiceProvider.GetRequiredService<IWorkflowActivityCache>();
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            Assert.True(await cache.HasStartActivityAsync(session, StartActivity));
            Assert.False(await cache.HasStartActivityAsync(session, UnusedActivity));
        });

        // Disable the workflow type.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var typeStore = scope.ServiceProvider.GetRequiredService<IWorkflowTypeStore>();
            var workflowType = await typeStore.GetAsync(workflowTypeId);

            workflowType.IsEnabled = false;
            await typeStore.SaveAsync(workflowType);
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var cache = scope.ServiceProvider.GetRequiredService<IWorkflowActivityCache>();
            var typeStore = scope.ServiceProvider.GetRequiredService<IWorkflowTypeStore>();
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            Assert.False(await cache.HasStartActivityAsync(session, StartActivity));
            Assert.Empty(await typeStore.GetByStartActivityAsync(StartActivity));
        });

        // Re-enable with a different start activity.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var typeStore = scope.ServiceProvider.GetRequiredService<IWorkflowTypeStore>();
            var workflowType = await typeStore.GetAsync(workflowTypeId);

            workflowType.IsEnabled = true;
            workflowType.Activities = [new ActivityRecord { ActivityId = "start-2", Name = UnusedActivity, IsStart = true }];
            await typeStore.SaveAsync(workflowType);
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var cache = scope.ServiceProvider.GetRequiredService<IWorkflowActivityCache>();
            var typeStore = scope.ServiceProvider.GetRequiredService<IWorkflowTypeStore>();
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            Assert.False(await cache.HasStartActivityAsync(session, StartActivity));
            Assert.True(await cache.HasStartActivityAsync(session, UnusedActivity));

            await typeStore.DeleteAsync(await typeStore.GetAsync(workflowTypeId));
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var cache = scope.ServiceProvider.GetRequiredService<IWorkflowActivityCache>();
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            Assert.False(await cache.HasStartActivityAsync(session, UnusedActivity));
        });
    }

    [Fact]
    public async Task GetByStartActivityAsync_WhenEnabledWorkflowTypeExists_CachesPerScopeAndClearsOnSave()
    {
        using var context = await CreateWorkflowsSiteAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var typeStore = scope.ServiceProvider.GetRequiredService<IWorkflowTypeStore>();
            await typeStore.SaveAsync(NewWorkflowType("scope-cache", isEnabled: true, StartActivity));
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var typeStore = scope.ServiceProvider.GetRequiredService<IWorkflowTypeStore>();

            var first = await typeStore.GetByStartActivityAsync(StartActivity);
            var second = await typeStore.GetByStartActivityAsync(StartActivity);

            Assert.Single(first);
            Assert.Same(first, second);

            // Saving clears the per-scope cache so subsequent lookups see the updated definition.
            var workflowType = first.Single();
            workflowType.IsEnabled = false;
            await typeStore.SaveAsync(workflowType);

            Assert.Empty(await typeStore.GetByStartActivityAsync(StartActivity));
        });
    }

    [Fact]
    public async Task HasBlockingActivityAsync_WhenWorkflowHaltedClearedDeletedAndTrimmed_StaysAccurate()
    {
        using var context = await CreateWorkflowsSiteAsync();
        var workflowTypeId = string.Empty;
        var workflowId = string.Empty;

        // Warm cache on an empty tenant.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var cache = scope.ServiceProvider.GetRequiredService<IWorkflowActivityCache>();
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            Assert.False(await cache.HasBlockingActivityAsync(session, BlockingActivity));
        });

        // Halt a new workflow instance and verify immediate visibility in the same scope before commit.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var cache = scope.ServiceProvider.GetRequiredService<IWorkflowActivityCache>();
            var typeStore = scope.ServiceProvider.GetRequiredService<IWorkflowTypeStore>();
            var workflowStore = scope.ServiceProvider.GetRequiredService<IWorkflowStore>();
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            var workflowType = NewWorkflowType("blocking-test", isEnabled: true, StartActivity);
            workflowTypeId = workflowType.WorkflowTypeId;
            await typeStore.SaveAsync(workflowType);

            var workflow = NewHaltedWorkflow("wf-1", workflowTypeId, BlockingActivity, DateTime.UtcNow.AddDays(-10));
            workflowId = workflow.WorkflowId;
            await workflowStore.SaveAsync(workflow);

            Assert.True(await cache.HasBlockingActivityAsync(session, BlockingActivity));
            Assert.Single(await workflowStore.ListByActivityNameAsync(BlockingActivity));
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var cache = scope.ServiceProvider.GetRequiredService<IWorkflowActivityCache>();
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            Assert.True(await cache.HasBlockingActivityAsync(session, BlockingActivity));
            Assert.False(await cache.HasBlockingActivityAsync(session, UnusedActivity));
        });

        // Clearing blocking activities (e.g., workflow resumed and finished) refreshes the cache after commit.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var workflowStore = scope.ServiceProvider.GetRequiredService<IWorkflowStore>();
            var workflow = await workflowStore.GetAsync(workflowId);
            workflow.BlockingActivities.Clear();
            workflow.Status = WorkflowStatus.Finished;
            await workflowStore.SaveAsync(workflow);
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var cache = scope.ServiceProvider.GetRequiredService<IWorkflowActivityCache>();
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            Assert.False(await cache.HasBlockingActivityAsync(session, BlockingActivity));
        });

        // Re-create a halted workflow and remove it via WorkflowStore.DeleteAsync.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var workflowStore = scope.ServiceProvider.GetRequiredService<IWorkflowStore>();
            var workflow = NewHaltedWorkflow("wf-2", workflowTypeId, BlockingActivity, DateTime.UtcNow.AddDays(-10));
            workflowId = workflow.WorkflowId;
            await workflowStore.SaveAsync(workflow);
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var workflowStore = scope.ServiceProvider.GetRequiredService<IWorkflowStore>();
            await workflowStore.DeleteAsync(await workflowStore.GetAsync(workflowId));
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var cache = scope.ServiceProvider.GetRequiredService<IWorkflowActivityCache>();
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            Assert.False(await cache.HasBlockingActivityAsync(session, BlockingActivity));
        });

        // Re-create a halted workflow and remove it via WorkflowTypeStore.DeleteAsync.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var workflowStore = scope.ServiceProvider.GetRequiredService<IWorkflowStore>();
            await workflowStore.SaveAsync(NewHaltedWorkflow("wf-3", workflowTypeId, BlockingActivity, DateTime.UtcNow.AddDays(-10)));
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var typeStore = scope.ServiceProvider.GetRequiredService<IWorkflowTypeStore>();
            await typeStore.DeleteAsync(await typeStore.GetAsync(workflowTypeId));
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var cache = scope.ServiceProvider.GetRequiredService<IWorkflowActivityCache>();
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            Assert.False(await cache.HasBlockingActivityAsync(session, BlockingActivity));
        });

        // Re-create a halted workflow and remove it via WorkflowTrimmingService.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var workflowStore = scope.ServiceProvider.GetRequiredService<IWorkflowStore>();
            await workflowStore.SaveAsync(NewHaltedWorkflow("wf-4", workflowTypeId, BlockingActivity, DateTime.UtcNow.AddDays(-10)));
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var siteService = scope.ServiceProvider.GetRequiredService<ISiteService>();
            var settings = await siteService.LoadSiteSettingsAsync();
            await siteService.UpdateSiteSettingsAsync(settings);

            var trimmingService = new WorkflowTrimmingService(
                siteService,
                scope.ServiceProvider.GetRequiredService<ISession>(),
                scope.ServiceProvider.GetRequiredService<global::OrchardCore.Modules.IClock>(),
                scope.ServiceProvider.GetRequiredService<IWorkflowExecutionJournal>(),
                scope.ServiceProvider.GetRequiredService<IWorkflowActivityCache>());

            var trimmed = await trimmingService.TrimWorkflowInstancesAsync(TimeSpan.FromDays(1), batchSize: 10);
            Assert.Equal(1, trimmed);
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var cache = scope.ServiceProvider.GetRequiredService<IWorkflowActivityCache>();
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            Assert.False(await cache.HasBlockingActivityAsync(session, BlockingActivity));
        });
    }

    [Fact]
    public async Task HasBlockingActivityAsync_WhenUncommittedSaveOrDeleteRolledBack_DoesNotPolluteCache()
    {
        using var context = await CreateWorkflowsSiteAsync();

        // Warm cache on an empty tenant.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var cache = scope.ServiceProvider.GetRequiredService<IWorkflowActivityCache>();
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            Assert.False(await cache.HasBlockingActivityAsync(session, BlockingActivity));
        });

        // Save a halted workflow, then cancel the transaction.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var cache = scope.ServiceProvider.GetRequiredService<IWorkflowActivityCache>();
            var workflowStore = scope.ServiceProvider.GetRequiredService<IWorkflowStore>();
            var documentStore = scope.ServiceProvider.GetRequiredService<IDocumentStore>();
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            await workflowStore.SaveAsync(NewHaltedWorkflow("wf-rollback-save", "type-1", BlockingActivity, DateTime.UtcNow));
            Assert.True(await cache.HasBlockingActivityAsync(session, BlockingActivity));

            await documentStore.CancelAsync();
        });

        // Next scope must still see false because the transaction rolled back.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var cache = scope.ServiceProvider.GetRequiredService<IWorkflowActivityCache>();
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            Assert.False(await cache.HasBlockingActivityAsync(session, BlockingActivity));
        });

        // Now commit a halted workflow.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var workflowStore = scope.ServiceProvider.GetRequiredService<IWorkflowStore>();
            await workflowStore.SaveAsync(NewHaltedWorkflow("wf-keep", "type-1", BlockingActivity, DateTime.UtcNow));
        });

        // Delete the workflow, check cache, and roll back the transaction.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var cache = scope.ServiceProvider.GetRequiredService<IWorkflowActivityCache>();
            var workflowStore = scope.ServiceProvider.GetRequiredService<IWorkflowStore>();
            var documentStore = scope.ServiceProvider.GetRequiredService<IDocumentStore>();
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            var workflow = await workflowStore.GetAsync("wf-keep");
            await workflowStore.DeleteAsync(workflow);
            Assert.True(await cache.HasBlockingActivityAsync(session, BlockingActivity));

            await documentStore.CancelAsync();
        });

        // Next scope must still see true because the delete rolled back.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var cache = scope.ServiceProvider.GetRequiredService<IWorkflowActivityCache>();
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            Assert.True(await cache.HasBlockingActivityAsync(session, BlockingActivity));
        });
    }

    [Fact]
    public async Task Stores_WithWarmEmptyCache_DoNotQuerySession()
    {
        using var context = await CreateWorkflowsSiteAsync();

        // Warm both caches on an empty tenant.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var typeStore = scope.ServiceProvider.GetRequiredService<IWorkflowTypeStore>();
            var workflowStore = scope.ServiceProvider.GetRequiredService<IWorkflowStore>();

            Assert.Empty(await typeStore.GetByStartActivityAsync(StartActivity));
            Assert.Empty(await workflowStore.ListByActivityNameAsync(BlockingActivity));
        });

        // With a strict mock ISession inside the tenant scope, any DB query throws immediately.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var cache = scope.ServiceProvider.GetRequiredService<IWorkflowActivityCache>();
            var strictSession = new Mock<ISession>(MockBehavior.Strict);

            var typeStore = new WorkflowTypeStore(
                strictSession.Object,
                Mock.Of<IWorkflowTypeVersionStore>(),
                Mock.Of<IWorkflowExecutionJournal>(),
                [],
                NullLogger<WorkflowTypeStore>.Instance,
                cache);

            var workflowStore = new WorkflowStore(
                strictSession.Object,
                [],
                NullLogger<WorkflowStore>.Instance,
                cache);

            Assert.Empty(await typeStore.GetByStartActivityAsync(StartActivity));
            Assert.Empty(await typeStore.GetByStartActivityAsync(UnusedActivity));
            Assert.Empty(await workflowStore.ListByActivityNameAsync(BlockingActivity));
            Assert.Empty(await workflowStore.ListByActivityNameAsync(UnusedActivity));

            strictSession.VerifyNoOtherCalls();
        });
    }

    private static async Task<SiteContext> CreateWorkflowsSiteAsync()
    {
        var context = new SiteContext();
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            var features = (await featuresManager.GetAvailableFeaturesAsync())
                .Where(feature => feature.Id == "OrchardCore.Workflows")
                .ToList();

            await featuresManager.UpdateFeaturesAsync([], features, force: true);
        });

        // Wait for the deferred activation of OrchardCore.Workflows migrations.
        await context.WaitForDeferredTasksAsync(TestContext.Current.CancellationToken);

        return context;
    }

    private static WorkflowType NewWorkflowType(string workflowTypeId, bool isEnabled, string startActivityName)
        => new()
        {
            WorkflowTypeId = workflowTypeId,
            Name = workflowTypeId,
            IsEnabled = isEnabled,
            Activities = [new ActivityRecord { ActivityId = "start", Name = startActivityName, IsStart = true }],
        };

    private static Workflow NewHaltedWorkflow(string workflowId, string workflowTypeId, string blockingActivityName, DateTime createdUtc)
        => new()
        {
            WorkflowId = workflowId,
            WorkflowTypeId = workflowTypeId,
            Status = WorkflowStatus.Halted,
            CreatedUtc = createdUtc,
            BlockingActivities =
            [
                new BlockingActivity
                {
                    ActivityId = "block-1",
                    Name = blockingActivityName,
                    IsStart = false,
                },
            ],
        };
}
