using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Abstractions.Indexing;
using OrchardCore.BackgroundJobs;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Indexing.Models;
using OrchardCore.Infrastructure.Entities;
using OrchardCore.Jobs;
using OrchardCore.Modules;

namespace OrchardCore.Indexing.Core;

public sealed class DefaultIndexProfileManager : IIndexProfileManager
{
    private readonly IIndexProfileStore _store;
    private readonly IEnumerable<IIndexProfileHandler> _handlers;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger _logger;

    public DefaultIndexProfileManager(
        IIndexProfileStore store,
        IEnumerable<IIndexProfileHandler> handlers,
        IServiceProvider serviceProvider,
        ILogger<DefaultIndexProfileManager> logger)
    {
        _store = store;
        _handlers = handlers;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async ValueTask<bool> DeleteAsync(IndexProfile indexProfile)
    {
        ArgumentNullException.ThrowIfNull(indexProfile);

        var deletingContext = new DeletingContext<IndexProfile>(indexProfile);
        await _handlers.InvokeAsync((handler, ctx) => handler.DeletingAsync(ctx), deletingContext, _logger);

        if (string.IsNullOrEmpty(indexProfile.Id))
        {
            return false;
        }

        var removed = await _store.DeleteAsync(indexProfile);

        var deletedContext = new DeletedContext<IndexProfile>(indexProfile);
        await _handlers.InvokeAsync((handler, ctx) => handler.DeletedAsync(ctx), deletedContext, _logger);

        return removed;
    }

    public async ValueTask<IndexProfile> FindByIdAsync(string id)
    {
        var index = await _store.FindByIdAsync(id);

        if (index is not null)
        {
            await LoadAsync(index);

            return index;
        }

        return null;
    }

    public async ValueTask<IndexProfile> FindByNameAsync(string name)
    {
        var index = await _store.FindByNameAsync(name);

        if (index is not null)
        {
            await LoadAsync(index);

            return index;
        }

        return null;
    }

    public async ValueTask<IndexProfile> FindByNameAndProviderAsync(string indexName, string providerName)
    {
        var index = await _store.FindByIndexNameAndProviderAsync(indexName, providerName);

        if (index is not null)
        {
            await LoadAsync(index);

            return index;
        }

        return null;
    }

    public async ValueTask<IEnumerable<IndexProfile>> GetByProviderAsync(string providerName)
    {
        var indexes = await _store.GetByProviderAsync(providerName);

        foreach (var index in indexes)
        {
            await LoadAsync(index);
        }

        return indexes;
    }

    public async ValueTask<IndexProfile> NewAsync(string providerName, string type, JsonNode data = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(providerName);
        ArgumentException.ThrowIfNullOrEmpty(type);

        var id = IdGenerator.GenerateId();

        var index = new IndexProfile()
        {
            Id = id,
            ProviderName = providerName,
            Type = type,
        };

        var initializingContext = new InitializingContext<IndexProfile>(index, data);
        await _handlers.InvokeAsync((handler, ctx) => handler.InitializingAsync(ctx), initializingContext, _logger);

        var initializedContext = new InitializedContext<IndexProfile>(index);
        await _handlers.InvokeAsync((handler, ctx) => handler.InitializedAsync(ctx), initializedContext, _logger);

        if (string.IsNullOrEmpty(index.Id))
        {
            index.Id = id;
        }

        return index;
    }

    public async ValueTask<PageResult<IndexProfile>> PageAsync<TQuery>(int page, int pageSize, TQuery context)
        where TQuery : QueryContext
    {
        var result = await _store.PageAsync(page, pageSize, context);

        foreach (var model in result.Models)
        {
            await LoadAsync(model);
        }
        return result;
    }

    public async ValueTask CreateAsync(IndexProfile index)
    {
        ArgumentNullException.ThrowIfNull(index);

        var creatingContext = new CreatingContext<IndexProfile>(index);
        await _handlers.InvokeAsync((handler, ctx) => handler.CreatingAsync(ctx), creatingContext, _logger);

        await _store.CreateAsync(index);

        var createdContext = new CreatedContext<IndexProfile>(index);
        await _handlers.InvokeAsync((handler, ctx) => handler.CreatedAsync(ctx), createdContext, _logger);
    }

    public async ValueTask UpdateAsync(IndexProfile index, JsonNode data = null)
    {
        ArgumentNullException.ThrowIfNull(index);

        var updatingContext = new UpdatingContext<IndexProfile>(index, data);
        await _handlers.InvokeAsync((handler, ctx) => handler.UpdatingAsync(ctx), updatingContext, _logger);

        await _store.UpdateAsync(index);

        var updatedContext = new UpdatedContext<IndexProfile>(index);
        await _handlers.InvokeAsync((handler, ctx) => handler.UpdatedAsync(ctx), updatedContext, _logger);
    }

    public async ValueTask<ValidationResultDetails> ValidateAsync(IndexProfile index)
    {
        ArgumentNullException.ThrowIfNull(index);

        var validatingContext = new ValidatingContext<IndexProfile>(index);
        await _handlers.InvokeAsync((handler, ctx) => handler.ValidatingAsync(ctx), validatingContext, _logger);

        var validatedContext = new ValidatedContext<IndexProfile>(index, validatingContext.Result);
        await _handlers.InvokeAsync((handler, ctx) => handler.ValidatedAsync(ctx), validatedContext, _logger);

        return validatingContext.Result;
    }

    public async ValueTask<IEnumerable<IndexProfile>> GetAllAsync()
    {
        var indexes = await _store.GetAllAsync();

        foreach (var index in indexes)
        {
            await LoadAsync(index);
        }

        return indexes;
    }

    public async ValueTask<IEnumerable<IndexProfile>> GetAsync(string providerName, string type)
    {
        var models = await _store.GetAsync(providerName, type);

        foreach (var model in models)
        {
            await LoadAsync(model);
        }

        return models;
    }

    public async ValueTask SynchronizeAsync(IndexProfile index)
    {
        ArgumentNullException.ThrowIfNull(index);

        // With the Jobs feature, the synchronization is a run of a job, recorded with its outcome, which doesn't wait
        // for the end of a request or of a job run. Two synchronizations of an index never run at once, and the most
        // recent one replaces the ones that didn't end. An index each server keeps for itself is synchronized by this
        // server. During the setup of a tenant, whose job runs only start once it runs, it is synchronized after the
        // request.
        if (_serviceProvider.GetService<IJobManager>() is { } jobManager
            && ShellScope.Context?.Settings.IsInitializing() != true
            && _serviceProvider.GetService<IOptions<JobOptions>>()?.Value.Find(IndexingConstants.SynchronizeJobName) is not null)
        {
            var isLocal = _serviceProvider.GetRequiredService<IOptions<IndexingOptions>>().Value.IsLocalProvider(index.ProviderName);
            var nodeId = _serviceProvider.GetRequiredService<IOptions<NodeOptions>>().Value.Id;

            await jobManager.EnqueueAsync(IndexingConstants.SynchronizeJobName, new { IndexProfileId = index.Id }, request =>
            {
                request.Title = index.Name;
                request.CorrelationId = index.Id;
                request.RequireCurrentNode = isLocal;
                request.ConcurrencyKey = isLocal ? $"{IndexingConstants.SynchronizeJobName}:{index.Id}:{nodeId}" : $"{IndexingConstants.SynchronizeJobName}:{index.Id}";
                request.CancelInProgress = true;
            });

            return;
        }

        await HttpBackgroundJob.ExecuteAfterEndOfRequestAsync("IndexProfileManager_Synchronize", async scope =>
        {
            // Resolve services from the new scope to avoid using disposed services.
            var handlers = scope.ServiceProvider.GetServices<IIndexProfileHandler>();
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<DefaultIndexProfileManager>>();

            try
            {
                var synchronizedContext = new IndexProfileSynchronizedContext(index);
                await handlers.InvokeAsync((handler, ctx) => handler.SynchronizedAsync(ctx), synchronizedContext, logger);
            }
            catch (Exception ex)
            {
                // Log synchronization errors without failing the entire background job
                logger.LogError(ex, "Error synchronizing index profile {IndexName}. The synchronization will be retried on the next background task run.", index.Name);
            }
        });
    }

    public async ValueTask ResetAsync(IndexProfile index)
    {
        ArgumentNullException.ThrowIfNull(index);

        var validatingContext = new IndexProfileResetContext(index);
        await _handlers.InvokeAsync((handler, ctx) => handler.ResetAsync(ctx), validatingContext, _logger);
    }

    private async ValueTask LoadAsync(IndexProfile index)
    {
        var loadedContext = new LoadedContext<IndexProfile>(index);

        await _handlers.InvokeAsync((handler, context) => handler.LoadedAsync(context), loadedContext, _logger);
    }
}
