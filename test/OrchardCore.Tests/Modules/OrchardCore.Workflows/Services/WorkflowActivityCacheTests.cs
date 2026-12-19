using System.Reflection;
using Microsoft.Extensions.Logging.Abstractions;
using OrchardCore.Tests.Modules.OrchardCore.Workflows.Versioning;
using OrchardCore.Workflows.Models;
using OrchardCore.Workflows.Services;
using YesSql;
using ISession = YesSql.ISession;

namespace OrchardCore.Tests.Modules.OrchardCore.Workflows.Services;

public sealed class WorkflowActivityCacheTests : IAsyncLifetime
{
    private const string StartActivity = "TestStartEvent";
    private const string BlockingActivity = "TestBlockingEvent";
    private const string UnusedActivity = "TestUnusedEvent";
    private const string AnotherUnusedActivity = "TestAnotherUnusedEvent";

    private VersioningTestDatabase _database;

    public async ValueTask InitializeAsync()
        => _database = await VersioningTestDatabase.CreateAsync();

    public ValueTask DisposeAsync()
        => _database.DisposeAsync();

    [Fact]
    public async Task GetByStartActivityAsync_UnknownActivityAfterInitialLoad_DoesNotQuerySession()
    {
        var (_, versions, _) = _database.CreateStores();
        await using var session = _database.Store.CreateSession();
        var (countingSession, counts) = CountingSession.Create(session);

        var typeStore = new WorkflowTypeStore(
            countingSession,
            versions,
            VersioningTestDatabase.CreateJournal(countingSession),
            [],
            NullLogger<WorkflowTypeStore>.Instance);

        Assert.Empty(await typeStore.GetByStartActivityAsync(UnusedActivity));
        Assert.Equal(1, counts.QueryCalls);

        Assert.Empty(await typeStore.GetByStartActivityAsync(AnotherUnusedActivity));
        Assert.Empty(await typeStore.GetByStartActivityAsync(UnusedActivity));

        Assert.Equal(1, counts.QueryCalls);
    }

    [Fact]
    public async Task ListByActivityNameAsync_UnknownActivityAfterInitialLoad_DoesNotQuerySession()
    {
        await using var session = _database.Store.CreateSession();
        var (countingSession, counts) = CountingSession.Create(session);

        var workflowStore = new WorkflowStore(countingSession, [], NullLogger<WorkflowStore>.Instance);

        Assert.Empty(await workflowStore.ListByActivityNameAsync(UnusedActivity));
        Assert.Equal(1, counts.CreateConnectionCalls);
        Assert.Equal(0, counts.QueryCalls);

        Assert.Empty(await workflowStore.ListByActivityNameAsync(AnotherUnusedActivity));
        Assert.Empty(await workflowStore.ListByActivityNameAsync(UnusedActivity));

        Assert.Equal(1, counts.CreateConnectionCalls);
        Assert.Equal(0, counts.QueryCalls);
    }

    [Fact]
    public async Task GetByStartActivityAsync_WhenWorkflowTypeSavedInSameScope_FindsIt()
    {
        var (session, _, typeStore) = _database.CreateStores();

        await using (session)
        {
            Assert.Empty(await typeStore.GetByStartActivityAsync(StartActivity));

            var workflowType = NewWorkflowType("type-same-scope", isEnabled: true, StartActivity);
            await typeStore.SaveAsync(workflowType);

            var found = await typeStore.GetByStartActivityAsync(StartActivity);
            Assert.Single(found);

            workflowType.IsEnabled = false;
            await typeStore.SaveAsync(workflowType);

            Assert.Empty(await typeStore.GetByStartActivityAsync(StartActivity));
        }
    }

    [Fact]
    public async Task ListByActivityNameAsync_WhenWorkflowHaltedInSameScope_FindsIt()
    {
        var (session, _, _) = _database.CreateStores();

        await using (session)
        {
            var workflowStore = new WorkflowStore(session, [], NullLogger<WorkflowStore>.Instance);

            Assert.Empty(await workflowStore.ListByActivityNameAsync(BlockingActivity));

            await workflowStore.SaveAsync(NewHaltedWorkflow("wf-same-scope", "type-1", BlockingActivity));

            var found = await workflowStore.ListByActivityNameAsync(BlockingActivity);
            Assert.Single(found);
        }
    }

    [Fact]
    public async Task Stores_NewScope_SeesChangesCommittedByAnotherScope()
    {
        // Warm scope 1 on an empty database.
        var (scope1Session, _, scope1Types) = _database.CreateStores();
        await using (scope1Session)
        {
            var scope1Workflows = new WorkflowStore(scope1Session, [], NullLogger<WorkflowStore>.Instance);

            Assert.Empty(await scope1Types.GetByStartActivityAsync(StartActivity));
            Assert.Empty(await scope1Workflows.ListByActivityNameAsync(BlockingActivity));
        }

        // Scope 2 saves and commits an enabled workflow type and a halted workflow.
        var (scope2Session, _, scope2Types) = _database.CreateStores();
        await using (scope2Session)
        {
            var scope2Workflows = new WorkflowStore(scope2Session, [], NullLogger<WorkflowStore>.Instance);

            await scope2Types.SaveAsync(NewWorkflowType("type-cross-scope", isEnabled: true, StartActivity));
            await scope2Workflows.SaveAsync(NewHaltedWorkflow("wf-cross-scope", "type-cross-scope", BlockingActivity));
            await scope2Session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        // Scope 3 sees both committed records.
        var (scope3Session, _, scope3Types) = _database.CreateStores();
        await using (scope3Session)
        {
            var scope3Workflows = new WorkflowStore(scope3Session, [], NullLogger<WorkflowStore>.Instance);

            Assert.Single(await scope3Types.GetByStartActivityAsync(StartActivity));
            Assert.Single(await scope3Workflows.ListByActivityNameAsync(BlockingActivity));
        }

        // Scope 4 deletes both and commits.
        var (scope4Session, _, scope4Types) = _database.CreateStores();
        await using (scope4Session)
        {
            var workflowType = await scope4Types.GetAsync("type-cross-scope");
            await scope4Types.DeleteAsync(workflowType);
            await scope4Session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        // Scope 5 sees the deletions.
        var (scope5Session, _, scope5Types) = _database.CreateStores();
        await using (scope5Session)
        {
            var scope5Workflows = new WorkflowStore(scope5Session, [], NullLogger<WorkflowStore>.Instance);

            Assert.Empty(await scope5Types.GetByStartActivityAsync(StartActivity));
            Assert.Empty(await scope5Workflows.ListByActivityNameAsync(BlockingActivity));
        }
    }

    private static WorkflowType NewWorkflowType(string workflowTypeId, bool isEnabled, string startActivityName)
        => new()
        {
            WorkflowTypeId = workflowTypeId,
            Name = workflowTypeId,
            IsEnabled = isEnabled,
            Activities = [new ActivityRecord { ActivityId = "start", Name = startActivityName, IsStart = true }],
        };

    private static Workflow NewHaltedWorkflow(string workflowId, string workflowTypeId, string blockingActivityName)
        => new()
        {
            WorkflowId = workflowId,
            WorkflowTypeId = workflowTypeId,
            Status = WorkflowStatus.Halted,
            CreatedUtc = VersioningTestDatabase.Now,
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

    private sealed class SessionCallCounts
    {
        public int QueryCalls { get; set; }

        public int CreateConnectionCalls { get; set; }
    }

#pragma warning disable CA1852 // DispatchProxy requires a non-sealed proxy base class.
    private class CountingSession : DispatchProxy
#pragma warning restore CA1852
    {
        private ISession _inner;
        private SessionCallCounts _counts;

        public static (ISession Session, SessionCallCounts Counts) Create(ISession inner)
        {
            var proxy = Create<ISession, CountingSession>();
            var counting = (CountingSession)(object)proxy;
            counting._inner = inner;
            counting._counts = new SessionCallCounts();

            return (proxy, counting._counts);
        }

        protected override object Invoke(MethodInfo targetMethod, object[] args)
        {
            switch (targetMethod.Name)
            {
                case nameof(ISession.Query):
                    _counts.QueryCalls++;
                    break;
                case nameof(ISession.CreateConnectionAsync):
                    _counts.CreateConnectionCalls++;
                    break;
            }

            return targetMethod.Invoke(_inner, args);
        }
    }
}
