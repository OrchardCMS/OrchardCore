using OrchardCore.Documents;
using OrchardCore.Integrations.Models;

namespace OrchardCore.Integrations.Services;

/// <summary>
/// Stores the integrations created from the admin or from recipes in a cached <see cref="IntegrationsDocument"/>,
/// and adds the read-only integrations defined in the configuration of the tenant.
/// </summary>
public sealed class DefaultIntegrationStore : IIntegrationStore
{
    private readonly IDocumentManager<IntegrationsDocument> _documentManager;
    private readonly IntegrationConfigurationReader _configurationReader;

    private Snapshot _snapshot;

    public DefaultIntegrationStore(
        IDocumentManager<IntegrationsDocument> documentManager,
        IntegrationConfigurationReader configurationReader)
    {
        _documentManager = documentManager;
        _configurationReader = configurationReader;
    }

    public async Task<IReadOnlyCollection<Integration>> GetAllAsync()
    {
        var document = await _documentManager.GetOrCreateImmutableAsync();

        return GetSnapshot(document).All;
    }

    public async Task<Integration> FindByIdAsync(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }

        if (_configurationReader.GetIntegrations().TryGetValue(id, out var configured))
        {
            return configured;
        }

        var document = await _documentManager.GetOrCreateImmutableAsync();

        return document.Integrations.TryGetValue(id, out var integration) ? integration : null;
    }

    public async Task SaveAsync(Integration integration)
    {
        ArgumentNullException.ThrowIfNull(integration);
        ArgumentException.ThrowIfNullOrEmpty(integration.Id);

        EnsureNotConfigured(integration.Id);

        var document = await _documentManager.GetOrCreateMutableAsync();

        document.Integrations[integration.Id] = integration;

        await _documentManager.UpdateAsync(document);
    }

    public async Task<bool> DeleteAsync(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return false;
        }

        EnsureNotConfigured(id);

        var document = await _documentManager.GetOrCreateMutableAsync();

        if (!document.Integrations.Remove(id))
        {
            return false;
        }

        await _documentManager.UpdateAsync(document);

        return true;
    }

    private void EnsureNotConfigured(string id)
    {
        if (_configurationReader.GetIntegrations().ContainsKey(id))
        {
            throw new InvalidOperationException($"The integration '{id}' is defined in the configuration of the tenant and can't be changed.");
        }
    }

    private Snapshot GetSnapshot(IntegrationsDocument document)
    {
        var snapshot = _snapshot;

        // The cached document is replaced when it changes, so the merged list is rebuilt for each new instance.
        if (snapshot is not null && ReferenceEquals(snapshot.Document, document))
        {
            return snapshot;
        }

        var configured = _configurationReader.GetIntegrations();

        var all = configured.Values
            .Concat(document.Integrations.Values.Where(integration => !configured.ContainsKey(integration.Id)))
            .ToArray();

        _snapshot = snapshot = new Snapshot(document, all);

        return snapshot;
    }

    private sealed record Snapshot(IntegrationsDocument Document, IReadOnlyCollection<Integration> All);
}
