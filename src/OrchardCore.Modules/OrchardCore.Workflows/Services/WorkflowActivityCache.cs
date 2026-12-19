using Dapper;
using OrchardCore.Documents;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Workflows.Indexes;
using OrchardCore.Workflows.Models;
using YesSql;

namespace OrchardCore.Workflows.Services;

/// <summary>
/// Default <see cref="IWorkflowActivityCache"/> implementation backed by <see cref="IVolatileDocumentManager{TDocument}"/>
/// version stamps and per-<see cref="ShellScope"/> uncommitted change tracking.
/// </summary>
public sealed class WorkflowActivityCache : IWorkflowActivityCache, IDisposable
{
    private readonly IVolatileDocumentManager<WorkflowTypeStartActivitiesState> _startActivitiesStateManager;
    private readonly IVolatileDocumentManager<WorkflowBlockingActivitiesState> _blockingActivitiesStateManager;
    private readonly SemaphoreSlim _startActivitiesSemaphore = new(1, 1);
    private readonly SemaphoreSlim _blockingActivitiesSemaphore = new(1, 1);

    private volatile ActivityNameEntry _startActivitiesEntry;
    private volatile ActivityNameEntry _blockingActivitiesEntry;

    public WorkflowActivityCache(
        IVolatileDocumentManager<WorkflowTypeStartActivitiesState> startActivitiesStateManager,
        IVolatileDocumentManager<WorkflowBlockingActivitiesState> blockingActivitiesStateManager)
    {
        _startActivitiesStateManager = startActivitiesStateManager;
        _blockingActivitiesStateManager = blockingActivitiesStateManager;
    }

    /// <inheritdoc />
    public async Task<bool> HasStartActivityAsync(ISession session, string activityName)
    {
        ArgumentNullException.ThrowIfNull(session);

        if (activityName is null || ShellScope.Current is null)
        {
            return true;
        }

        var scopeState = ShellScope.GetFeature<WorkflowActivityScopeState>();
        if (scopeState?.StartActivitiesDirty == true)
        {
            return true;
        }

        var state = await _startActivitiesStateManager.GetOrCreateImmutableAsync();
        var entry = _startActivitiesEntry;

        if (entry is null || entry.Identifier != state.Identifier)
        {
            entry = await RefreshStartActivitiesAsync(session, state.Identifier);
        }

        return entry.ActivityNames.Contains(activityName);
    }

    /// <inheritdoc />
    public async Task<bool> HasBlockingActivityAsync(ISession session, string activityName)
    {
        ArgumentNullException.ThrowIfNull(session);

        if (activityName is null || ShellScope.Current is null)
        {
            return true;
        }

        var scopeState = ShellScope.GetFeature<WorkflowActivityScopeState>();
        if (scopeState?.AddedBlockingActivities.Contains(activityName) == true)
        {
            return true;
        }

        var state = await _blockingActivitiesStateManager.GetOrCreateImmutableAsync();
        var entry = _blockingActivitiesEntry;

        if (entry is null || entry.Identifier != state.Identifier)
        {
            if (scopeState?.HasUncommittedBlockingRemoval == true)
            {
                return true;
            }

            entry = await RefreshBlockingActivitiesAsync(session, state.Identifier);
        }

        return entry.ActivityNames.Contains(activityName);
    }

    /// <inheritdoc />
    public Task InvalidateStartActivitiesAsync()
    {
        if (ShellScope.Current is null)
        {
            return Task.CompletedTask;
        }

        var scopeState = ShellScope.GetOrCreateFeature<WorkflowActivityScopeState>();
        scopeState.StartActivitiesDirty = true;

        return _startActivitiesStateManager.UpdateAsync(new WorkflowTypeStartActivitiesState());
    }

    /// <inheritdoc />
    public async Task NotifyWorkflowSavedAsync(Workflow workflow, bool isNew)
    {
        ArgumentNullException.ThrowIfNull(workflow);

        if (ShellScope.Current is null)
        {
            return;
        }

        if (workflow.BlockingActivities.Count == 0)
        {
            // A brand-new workflow without blocking activities never enters WorkflowBlockingActivitiesIndex.
            // Updating an existing workflow may have cleared its blocking activities, so lazily refresh after commit.
            if (!isNew)
            {
                var removalScopeState = ShellScope.GetOrCreateFeature<WorkflowActivityScopeState>();
                removalScopeState.HasUncommittedBlockingRemoval = true;
                await _blockingActivitiesStateManager.UpdateAsync(new WorkflowBlockingActivitiesState());
            }

            return;
        }

        var scopeState = ShellScope.GetOrCreateFeature<WorkflowActivityScopeState>();
        var state = await _blockingActivitiesStateManager.GetOrCreateImmutableAsync();
        var entry = _blockingActivitiesEntry;
        var needsUpdate = entry is null || entry.Identifier != state.Identifier;

        foreach (var blockingActivity in workflow.BlockingActivities)
        {
            if (blockingActivity.Name is null)
            {
                continue;
            }

            scopeState.AddedBlockingActivities.Add(blockingActivity.Name);

            if (!needsUpdate && !entry.ActivityNames.Contains(blockingActivity.Name))
            {
                needsUpdate = true;
            }
        }

        if (needsUpdate)
        {
            await _blockingActivitiesStateManager.UpdateAsync(new WorkflowBlockingActivitiesState());
        }
    }

    /// <inheritdoc />
    public Task InvalidateBlockingActivitiesAsync()
    {
        if (ShellScope.Current is null)
        {
            return Task.CompletedTask;
        }

        var scopeState = ShellScope.GetOrCreateFeature<WorkflowActivityScopeState>();
        scopeState.HasUncommittedBlockingRemoval = true;

        return _blockingActivitiesStateManager.UpdateAsync(new WorkflowBlockingActivitiesState());
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _startActivitiesSemaphore.Dispose();
        _blockingActivitiesSemaphore.Dispose();
    }

    private async Task<ActivityNameEntry> RefreshStartActivitiesAsync(ISession session, string identifier)
    {
        await _startActivitiesSemaphore.WaitAsync();
        try
        {
            var entry = _startActivitiesEntry;
            if (entry is not null && entry.Identifier == identifier)
            {
                return entry;
            }

            var indexes = await session
                .QueryIndex<WorkflowTypeStartActivitiesIndex>(index => index.IsEnabled)
                .ListAsync();

            var activityNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var index in indexes)
            {
                if (index.StartActivityName is not null)
                {
                    activityNames.Add(index.StartActivityName);
                }
            }

            entry = new ActivityNameEntry(identifier, activityNames);
            _startActivitiesEntry = entry;

            return entry;
        }
        finally
        {
            _startActivitiesSemaphore.Release();
        }
    }

    private async Task<ActivityNameEntry> RefreshBlockingActivitiesAsync(ISession session, string identifier)
    {
        await _blockingActivitiesSemaphore.WaitAsync();
        try
        {
            var entry = _blockingActivitiesEntry;
            if (entry is not null && entry.Identifier == identifier)
            {
                return entry;
            }

            var configuration = session.Store.Configuration;
            var sqlBuilder = configuration.SqlDialect.CreateBuilder(configuration.TablePrefix);
            sqlBuilder.Select();
            sqlBuilder.Distinct();
            sqlBuilder.Selector(nameof(WorkflowBlockingActivitiesIndex), nameof(WorkflowBlockingActivitiesIndex.ActivityName), configuration.Schema);
            sqlBuilder.Table(nameof(WorkflowBlockingActivitiesIndex), alias: null, configuration.Schema);

            // Use the existing session connection; do not dispose it.
            var connection = await session.CreateConnectionAsync();
            var names = await connection.QueryAsync<string>(sqlBuilder.ToSqlString(), param: null, session.CurrentTransaction);

            var activityNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var name in names)
            {
                if (name is not null)
                {
                    activityNames.Add(name);
                }
            }

            entry = new ActivityNameEntry(identifier, activityNames);
            _blockingActivitiesEntry = entry;

            return entry;
        }
        finally
        {
            _blockingActivitiesSemaphore.Release();
        }
    }

    private sealed class ActivityNameEntry
    {
        public ActivityNameEntry(string identifier, HashSet<string> activityNames)
        {
            Identifier = identifier;
            ActivityNames = activityNames;
        }

        public string Identifier { get; }

        public HashSet<string> ActivityNames { get; }
    }

    private sealed class WorkflowActivityScopeState
    {
        public bool StartActivitiesDirty { get; set; }

        public bool HasUncommittedBlockingRemoval { get; set; }

        public HashSet<string> AddedBlockingActivities { get; } = new(StringComparer.Ordinal);
    }
}
