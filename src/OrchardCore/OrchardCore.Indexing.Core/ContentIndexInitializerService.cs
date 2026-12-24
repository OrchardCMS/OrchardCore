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

        // If the shell is activated there is no migration in progress.
        if (!ShellScope.Context.IsActivated)
        {
            return Task.CompletedTask;
        }

        _initialized = true;

        ShellScope.AddDeferredTask(async scope =>
        {
            var indexStore = scope.ServiceProvider.GetRequiredService<IIndexProfileStore>();
            var indexingOptions = scope.ServiceProvider.GetRequiredService<IOptions<IndexingOptions>>().Value;

            var indexes = await indexStore.GetAllAsync();

            var createdIndexIds = new List<string>();

            var indexManagers = new Dictionary<string, IIndexManager>();

            foreach (var index in indexes)
            {
                if (!indexManagers.TryGetValue(index.ProviderName, out var indexManager))
                {
                    indexManager = scope.ServiceProvider.GetKeyedService<IIndexManager>(index.ProviderName);
                    indexManagers[index.ProviderName] = indexManager;
                }

                if (indexManager is null)
                {
                    continue;
                }

                if (!await indexManager.ExistsAsync(index.IndexFullName))
                {
                    await indexManager.CreateAsync(index);
                }

                // Each server updates the indexes it keeps for itself. The indexes all the servers share are updated
                // by a single server, as a run of the content indexing job that the indexing background task queues.
                if (indexingOptions.IsLocalProvider(index.ProviderName))
                {
                    createdIndexIds.Add(index.Id);
                }
            }

            if (createdIndexIds.Count > 0)
            {
                await HttpBackgroundJob.ExecuteAfterEndOfRequestAsync("ContentIndexInitializerService", createdIndexIds, async (s, ids) =>
                {
                    var indexingService = s.ServiceProvider.GetRequiredService<ContentIndexingService>();

                    await indexingService.ProcessRecordsAsync(ids);
                });
            }
        });

        return Task.CompletedTask;
    }
}
