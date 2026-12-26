using Microsoft.Extensions.Logging.Abstractions;
using OrchardCore.Tests.Modules.OrchardCore.Workflows.Versioning;
using OrchardCore.Workflows.Models;
using OrchardCore.Workflows.Services;
using ISession = YesSql.ISession;

namespace OrchardCore.Tests.Modules.OrchardCore.Workflows.Services;

public sealed class WorkflowStoreTests : IAsyncLifetime
{
    private VersioningTestDatabase _database;

    public async ValueTask InitializeAsync()
        => _database = await VersioningTestDatabase.CreateAsync();

    public ValueTask DisposeAsync()
        => _database.DisposeAsync();

    [Fact]
    public async Task ListByActivityNameAsync_NoWorkflowHaltedOnActivity_QueriesOncePerScope()
    {
        var (session, _, _) = _database.CreateStores();
        var store = CreateStore(session);

        Assert.Empty(await store.ListByActivityNameAsync("SignalEvent"));

        // A disposed session throws when it is used.
        await session.DisposeAsync();

        Assert.Empty(await store.ListByActivityNameAsync("SignalEvent"));
        Assert.Empty(await store.ListByActivityNameAsync("TimerEvent"));
    }

    [Fact]
    public async Task ListByActivityNameAsync_WorkflowHaltedInSameScope_ReturnsWorkflow()
    {
        var (session, _, _) = _database.CreateStores();
        var store = CreateStore(session);

        Assert.Empty(await store.ListByActivityNameAsync("SignalEvent"));

        await store.SaveAsync(NewHaltedWorkflow("SignalEvent"));

        Assert.Single(await store.ListByActivityNameAsync("SignalEvent"));
    }

    [Fact]
    public async Task ListByActivityNameAsync_WorkflowHaltedInPreviousScope_ReturnsWorkflow()
    {
        var (session, _, _) = _database.CreateStores();
        await CreateStore(session).SaveAsync(NewHaltedWorkflow("SignalEvent"));
        await session.SaveChangesAsync(TestContext.Current.CancellationToken);

        var (reading, _, _) = _database.CreateStores();
        var store = CreateStore(reading);

        Assert.Single(await store.ListByActivityNameAsync("SignalEvent"));
        Assert.Empty(await store.ListByActivityNameAsync("TimerEvent"));
    }

    private static WorkflowStore CreateStore(ISession session)
        => new(session, [], NullLogger<WorkflowStore>.Instance);

    private static Workflow NewHaltedWorkflow(string activityName)
        => new()
        {
            WorkflowId = "workflow-1",
            WorkflowTypeId = "type-1",
            Status = WorkflowStatus.Halted,
            CreatedUtc = VersioningTestDatabase.Now,
            BlockingActivities = [new BlockingActivity { ActivityId = "wait", Name = activityName }],
        };
}
