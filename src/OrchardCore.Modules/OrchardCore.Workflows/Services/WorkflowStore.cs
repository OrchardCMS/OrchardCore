using Dapper;
using Microsoft.Extensions.Logging;
using OrchardCore.Modules;
using OrchardCore.Workflows.Indexes;
using OrchardCore.Workflows.Models;
using YesSql;
using YesSql.Services;

namespace OrchardCore.Workflows.Services;

public class WorkflowStore : IWorkflowStore
{
    private readonly ISession _session;
    private readonly IEnumerable<IWorkflowHandler> _handlers;
    private readonly ILogger _logger;
    private HashSet<string> _blockingActivities;

    public WorkflowStore(
        ISession session,
        IEnumerable<IWorkflowHandler> handlers,
        ILogger<WorkflowStore> logger)
    {
        _handlers = handlers;
        _session = session;
        _logger = logger;
    }

    public Task<int> CountAsync(string workflowTypeId = null)
    {
        return FilterByWorkflowTypeId(_session.Query<Workflow, WorkflowIndex>(), workflowTypeId).CountAsync();
    }

    public async Task<bool> HasHaltedInstanceAsync(string workflowTypeId)
    {
        return (await _session.Query<Workflow, WorkflowBlockingActivitiesIndex>(x => x.WorkflowTypeId == workflowTypeId).FirstOrDefaultAsync()) != null;
    }

    public async Task<bool> HasHaltedInstanceAsync(string workflowTypeId, string correlationId)
    {
        return (await _session.Query<Workflow, WorkflowBlockingActivitiesIndex>(x => x.WorkflowTypeId == workflowTypeId && x.WorkflowCorrelationId == (correlationId ?? "")).FirstOrDefaultAsync()) != null;
    }

    public async Task<IEnumerable<Workflow>> ListAsync(string workflowTypeId = null, int? skip = null, int? take = null)
    {
        var query = (IQuery<Workflow>)FilterByWorkflowTypeId(_session.Query<Workflow, WorkflowIndex>(), workflowTypeId)
            .OrderByDescending(x => x.CreatedUtc);

        if (skip != null)
        {
            query = query.Skip(skip.Value);
        }

        if (take != null)
        {
            query = query.Take(take.Value);
        }

        return await query.ListAsync();
    }

    public async Task<IEnumerable<Workflow>> ListAsync(IEnumerable<string> workflowTypeIds)
    {
        return await _session.Query<Workflow, WorkflowIndex>(x => x.WorkflowTypeId.IsIn(workflowTypeIds)).ListAsync();
    }

    public async Task<IEnumerable<Workflow>> ListDueRetriesAsync(DateTime utcNow, int take)
    {
        return await _session
            .Query<Workflow, WorkflowIndex>(index => index.WorkflowStatus == WorkflowStatus.Faulted && index.RetryDueUtc != null && index.RetryDueUtc <= utcNow)
            .OrderBy(index => index.RetryDueUtc)
            .Take(take)
            .ListAsync();
    }

    public Task<Workflow> GetAsync(long id)
    {
        return _session.GetAsync<Workflow>(id);
    }

    public Task<Workflow> GetAsync(string workflowId)
    {
        return _session.Query<Workflow, WorkflowBlockingActivitiesIndex>(x => x.WorkflowId == workflowId).FirstOrDefaultAsync();
    }

    public async Task<IEnumerable<Workflow>> GetAsync(IEnumerable<string> workflowIds)
    {
        return await _session.Query<Workflow, WorkflowBlockingActivitiesIndex>(x => x.WorkflowId.IsIn(workflowIds)).ListAsync();
    }

    public Task<IEnumerable<Workflow>> GetAsync(IEnumerable<long> ids)
    {
        return _session.GetAsync<Workflow>(ids.ToArray());
    }

    public async Task<IEnumerable<Workflow>> ListAsync(string workflowTypeId, IEnumerable<string> blockingActivityIds)
    {
        return await _session
            .Query<Workflow, WorkflowBlockingActivitiesIndex>(index =>
                index.WorkflowTypeId == workflowTypeId &&
                index.ActivityId.IsIn(blockingActivityIds))
            .ListAsync();
    }

    public async Task<IEnumerable<Workflow>> ListAsync(string workflowTypeId, string activityName, string correlationId = null, bool isAlwaysCorrelated = false)
    {
        var query = _session.Query<Workflow, WorkflowBlockingActivitiesIndex>();

        if (isAlwaysCorrelated)
        {
            query = query.Where(index => index.WorkflowTypeId == workflowTypeId && index.ActivityName == activityName);
        }
        else
        {
            query = query.Where(index => index.WorkflowTypeId == workflowTypeId && index.ActivityName == activityName && index.WorkflowCorrelationId == (correlationId ?? ""));
        }

        return await query.ListAsync();
    }

    public async Task<IEnumerable<Workflow>> ListByActivityNameAsync(string activityName, string correlationId = null, bool isAlwaysCorrelated = false)
    {
        if (activityName is null)
        {
            return [];
        }

        if (_blockingActivities is null)
        {
            await _session.FlushAsync();

            var configuration = _session.Store.Configuration;
            var sqlBuilder = configuration.SqlDialect.CreateBuilder(configuration.TablePrefix);
            sqlBuilder.Select();
            sqlBuilder.Distinct();
            sqlBuilder.Selector(nameof(WorkflowBlockingActivitiesIndex), nameof(WorkflowBlockingActivitiesIndex.ActivityName), configuration.Schema);
            sqlBuilder.Table(nameof(WorkflowBlockingActivitiesIndex), alias: null, configuration.Schema);

            // Use existing session connection. Do not use 'using' or dispose the connection.
            var connection = await _session.CreateConnectionAsync();
            var names = await connection.QueryAsync<string>(sqlBuilder.ToSqlString(), param: null, _session.CurrentTransaction);

            var blockingActivities = new HashSet<string>(StringComparer.Ordinal);
            foreach (var name in names)
            {
                if (name is not null)
                {
                    blockingActivities.Add(name);
                }
            }

            _blockingActivities = blockingActivities;
        }

        if (!_blockingActivities.Contains(activityName))
        {
            return [];
        }

        var query = _session.Query<Workflow, WorkflowBlockingActivitiesIndex>();

        if (isAlwaysCorrelated)
        {
            query = query.Where(index => index.ActivityName == activityName);
        }
        else
        {
            query = query.Where(index => index.ActivityName == activityName && index.WorkflowCorrelationId == (correlationId ?? ""));
        }

        return await query.ListAsync();
    }

    public async Task SaveAsync(Workflow workflow)
    {
        var isNew = workflow.Id == 0;
        await _session.SaveAsync(workflow);

        if (_blockingActivities is not null)
        {
            foreach (var blockingActivity in workflow.BlockingActivities)
            {
                if (blockingActivity.Name is not null)
                {
                    _blockingActivities.Add(blockingActivity.Name);
                }
            }
        }

        if (isNew)
        {
            var context = new WorkflowCreatedContext(workflow);
            await _handlers.InvokeAsync((handler, context) => handler.CreatedAsync(context), context, _logger);
        }
        else
        {
            var context = new WorkflowUpdatedContext(workflow);
            await _handlers.InvokeAsync((handler, context) => handler.UpdatedAsync(context), context, _logger);
        }

        // Allow an atomic workflow to get up to date data.
        await _session.FlushAsync();
    }

    public async Task DeleteAsync(Workflow workflow)
    {
        _session.Delete(workflow);

        var context = new WorkflowDeletedContext(workflow);
        await _handlers.InvokeAsync((handler, context) => handler.DeletedAsync(context), context, _logger);
    }

    private static IQuery<Workflow, WorkflowIndex> FilterByWorkflowTypeId(IQuery<Workflow, WorkflowIndex> query, string workflowTypeId)
    {
        if (workflowTypeId != null)
        {
            query = query.Where(x => x.WorkflowTypeId == workflowTypeId);
        }

        return query;
    }
}
