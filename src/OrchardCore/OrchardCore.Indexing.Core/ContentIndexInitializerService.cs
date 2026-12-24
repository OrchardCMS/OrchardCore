using Microsoft.Extensions.DependencyInjection;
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
        ShellScope.AddDeferredTask(_ => HttpBackgroundJob.ExecuteAfterEndOfRequestAsync("ContentIndexInitializerService", InitializeIndexesAsync));

        return Task.CompletedTask;
    }

    private static async Task InitializeIndexesAsync(ShellScope scope)
    {
        var indexStore = scope.ServiceProvider.GetRequiredService<IIndexProfileStore>();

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

            createdIndexIds.Add(index.Id);
        }

        if (createdIndexIds.Count > 0)
        {
            var indexingService = scope.ServiceProvider.GetRequiredService<ContentIndexingService>();

            await indexingService.ProcessRecordsAsync(createdIndexIds);
        }
    }
}
