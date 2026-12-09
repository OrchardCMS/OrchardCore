using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using OrchardCore.Infrastructure.Entities;
using OrchardCore.Integrations.Models;
using OrchardCore.Modules;

namespace OrchardCore.Integrations.Services;

/// <summary>
/// The default <see cref="IIntegrationManager"/>, invoking the registered <see cref="IIntegrationHandler"/> services.
/// </summary>
public sealed class DefaultIntegrationManager : IIntegrationManager
{
    private readonly IIntegrationStore _store;
    private readonly IEnumerable<IIntegrationHandler> _handlers;
    private readonly ILogger _logger;

    public DefaultIntegrationManager(
        IIntegrationStore store,
        IEnumerable<IIntegrationHandler> handlers,
        ILogger<DefaultIntegrationManager> logger)
    {
        _store = store;
        _handlers = handlers;
        _logger = logger;
    }

    public Task<IReadOnlyCollection<Integration>> GetAllAsync()
        => _store.GetAllAsync();

    public async Task<IEnumerable<Integration>> GetByProviderAsync(string providerName)
    {
        ArgumentException.ThrowIfNullOrEmpty(providerName);

        var integrations = await _store.GetAllAsync();

        return integrations.Where(integration => string.Equals(integration.ProviderName, providerName, StringComparison.Ordinal));
    }

    public async Task<Integration> FindByIdAsync(string id)
    {
        var integration = await _store.FindByIdAsync(id);

        return await LoadAsync(integration);
    }

    public async Task<Integration> FindByNameAsync(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        var integrations = await _store.GetAllAsync();

        var integration = integrations.FirstOrDefault(integration => string.Equals(integration.Name, name, StringComparison.OrdinalIgnoreCase));

        return await LoadAsync(integration);
    }

    public async Task<Integration> NewAsync(string providerName, JsonNode data = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(providerName);

        var id = IdGenerator.GenerateId();

        var integration = new Integration
        {
            Id = id,
            ProviderName = providerName,
            IsEnabled = true,
        };

        var initializingContext = new InitializingContext<Integration>(integration, data);
        await _handlers.InvokeAsync((handler, context) => handler.InitializingAsync(context), initializingContext, _logger);

        var initializedContext = new InitializedContext<Integration>(integration);
        await _handlers.InvokeAsync((handler, context) => handler.InitializedAsync(context), initializedContext, _logger);

        // A handler may not change the identity of the integration.
        integration.Id = id;
        integration.ProviderName = providerName;

        return integration;
    }

    public async Task<ValidationResultDetails> ValidateAsync(Integration integration)
    {
        ArgumentNullException.ThrowIfNull(integration);

        var validatingContext = new ValidatingContext<Integration>(integration);
        await _handlers.InvokeAsync((handler, context) => handler.ValidatingAsync(context), validatingContext, _logger);

        var validatedContext = new ValidatedContext<Integration>(integration, validatingContext.Result);
        await _handlers.InvokeAsync((handler, context) => handler.ValidatedAsync(context), validatedContext, _logger);

        return validatingContext.Result;
    }

    public async Task CreateAsync(Integration integration)
    {
        ArgumentNullException.ThrowIfNull(integration);

        if (string.IsNullOrEmpty(integration.Id))
        {
            integration.Id = IdGenerator.GenerateId();
        }

        var creatingContext = new CreatingContext<Integration>(integration);
        await _handlers.InvokeAsync((handler, context) => handler.CreatingAsync(context), creatingContext, _logger);

        await _store.SaveAsync(integration);

        var createdContext = new CreatedContext<Integration>(integration);
        await _handlers.InvokeAsync((handler, context) => handler.CreatedAsync(context), createdContext, _logger);
    }

    public async Task UpdateAsync(Integration integration, JsonNode data = null)
    {
        ArgumentNullException.ThrowIfNull(integration);
        ArgumentException.ThrowIfNullOrEmpty(integration.Id);

        var updatingContext = new UpdatingContext<Integration>(integration, data);
        await _handlers.InvokeAsync((handler, context) => handler.UpdatingAsync(context), updatingContext, _logger);

        await _store.SaveAsync(integration);

        var updatedContext = new UpdatedContext<Integration>(integration);
        await _handlers.InvokeAsync((handler, context) => handler.UpdatedAsync(context), updatedContext, _logger);
    }

    public async Task<bool> DeleteAsync(Integration integration)
    {
        ArgumentNullException.ThrowIfNull(integration);

        if (string.IsNullOrEmpty(integration.Id))
        {
            return false;
        }

        var deletingContext = new DeletingContext<Integration>(integration);
        await _handlers.InvokeAsync((handler, context) => handler.DeletingAsync(context), deletingContext, _logger);

        var deleted = await _store.DeleteAsync(integration.Id);

        if (deleted)
        {
            var deletedContext = new DeletedContext<Integration>(integration);
            await _handlers.InvokeAsync((handler, context) => handler.DeletedAsync(context), deletedContext, _logger);
        }

        return deleted;
    }

    private async Task<Integration> LoadAsync(Integration integration)
    {
        if (integration is null)
        {
            return null;
        }

        // The cached instance is shared, so the caller gets a copy it can change.
        var copy = integration.Clone();

        var loadedContext = new LoadedContext<Integration>(copy);
        await _handlers.InvokeAsync((handler, context) => handler.LoadedAsync(context), loadedContext, _logger);

        return copy;
    }
}
