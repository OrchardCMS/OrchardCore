using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.BackgroundJobs;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Modules;

namespace OrchardCore.Indexing.Core;

public sealed class ContentIndexInitializerService : ModularTenantEvents
{
    private readonly ShellSettings _shellSettings;

    private bool _initialized;

    public ContentIndexInitializerService(ShellSettings shellSettings)
    {
        _shellSettings = shellSettings;
    }

    public override Task ActivatedAsync()
    {
        if (!_shellSettings.IsRunning() || _initialized)
        {
            return Task.CompletedTask;
        }

        _initialized = true;

        // The migrations of the tenant can create index profiles in their own deferred tasks, which run before this one.
        // The indexes can be on a remote server, so a background job initializes them without delaying the first request.
        ShellScope.AddDeferredTask(_ => HttpBackgroundJob.ExecuteAfterEndOfRequestAsync("ContentIndexInitializerService", scope => InitializeIndexesAsync(scope.ServiceProvider)));

        return Task.CompletedTask;
    }

    internal static async Task InitializeIndexesAsync(IServiceProvider serviceProvider)
    {
        var indexStore = serviceProvider.GetRequiredService<IIndexProfileStore>();
        var indexingOptions = serviceProvider.GetRequiredService<IOptions<IndexingOptions>>().Value;

        var indexes = await indexStore.GetAllAsync();

        var localIndexIds = new List<string>();

        var indexManagers = new Dictionary<string, IIndexManager>();

        foreach (var index in indexes)
        {
            if (!indexManagers.TryGetValue(index.ProviderName, out var indexManager))
            {
                indexManager = serviceProvider.GetKeyedService<IIndexManager>(index.ProviderName);
                indexManagers[index.ProviderName] = indexManager;
            }

            if (indexManager is null)
            {
                continue;
            }

            if (!await indexManager.ExistsAsync(index.IndexFullName) && await indexManager.CreateAsync(index))
            {
                // Some providers don't store the id of the last task with the index, so the one of an index that was
                // removed remains, and the new index would only get the next changes.
                var documentIndexManager = serviceProvider.GetKeyedService<IDocumentIndexManager>(index.ProviderName);

                if (documentIndexManager is not null)
                {
                    await documentIndexManager.SetLastTaskIdAsync(index, 0);
                }
            }

            // Each server updates the indexes it keeps for itself. The indexes all the servers share are updated
            // by a single server, as a run of the content indexing job that the indexing background task queues.
            if (indexingOptions.IsLocalProvider(index.ProviderName))
            {
                localIndexIds.Add(index.Id);
            }
        }

        if (localIndexIds.Count > 0)
        {
            var indexingService = serviceProvider.GetRequiredService<ContentIndexingService>();

            await indexingService.ProcessRecordsAsync(localIndexIds);
        }
    }
}
