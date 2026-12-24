using System.Text.Json;
using System.Text.Json.Nodes;
using OrchardCore.ContentManagement;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Indexing;
using OrchardCore.Indexing.Core;
using OrchardCore.Indexing.Models;
using OrchardCore.Lucene;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.Apis.Lucene;

public class ContentIndexInitializerServiceTests
{
    private const string IndexName = "ArticleIndex";

    [Fact]
    public async Task TenantStart_UnprocessedIndexingTask_UpdatesIndex()
    {
        using var context = new LuceneContext();
        await context.InitializeAsync();
        await context.WaitForHttpBackgroundJobsAsync(TestContext.Current.CancellationToken);

        string contentItemId = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var contentManager = scope.ServiceProvider.GetRequiredService<IContentManager>();

            var contentItem = await contentManager.NewAsync("Article");
            contentItem.DisplayText = "Missed article";
            await contentManager.CreateAsync(contentItem, VersionOptions.Published);

            contentItemId = contentItem.ContentItemId;
        });

        // The article is indexed at the end of the scope that creates it. Remove it from the index to get the
        // index of another server, which didn't process the indexing task of the article.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var indexProfile = await GetIndexProfileAsync(scope);
            var documentIndexManager = GetDocumentIndexManager(scope);

            await documentIndexManager.DeleteDocumentsAsync(indexProfile, [contentItemId]);

            var lastTaskId = await documentIndexManager.GetLastTaskIdAsync(indexProfile);
            var unprocessedTasks = await scope.ServiceProvider.GetRequiredService<IIndexingTaskManager>()
                .GetIndexingTasksAsync(lastTaskId, 100, IndexingConstants.ContentsIndexSource);

            Assert.Contains(unprocessedTasks, task => task.RecordId == contentItemId);
        });

        Assert.DoesNotContain(contentItemId, await GetIndexedContentItemIdsAsync(context));

        await RestartTenantAsync(context);

        Assert.Contains(contentItemId, await GetIndexedContentItemIdsAsync(context));
    }

    [Fact]
    public async Task TenantStart_MissingIndex_CreatesAndFillsIndex()
    {
        using var context = new LuceneContext();
        await context.InitializeAsync();
        await context.WaitForHttpBackgroundJobsAsync(TestContext.Current.CancellationToken);

        var contentItemIds = await GetIndexedContentItemIdsAsync(context);

        Assert.NotEmpty(contentItemIds);

        // The files of the index and the id of its last task are local to a server, so a new server has neither.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var indexProfile = await GetIndexProfileAsync(scope);
            var indexManager = scope.ServiceProvider.GetRequiredKeyedService<IIndexManager>(LuceneConstants.ProviderName);

            await indexManager.DeleteAsync(indexProfile);
            await GetDocumentIndexManager(scope).SetLastTaskIdAsync(indexProfile, 0);

            Assert.False(await indexManager.ExistsAsync(indexProfile.IndexFullName));
        });

        await RestartTenantAsync(context);

        Assert.Equal(contentItemIds.Order(), (await GetIndexedContentItemIdsAsync(context)).Order());
    }

    private static async Task RestartTenantAsync(LuceneContext context)
    {
        await context.UsingTenantScopeAsync(scope =>
        {
            var shellHost = scope.ServiceProvider.GetRequiredService<IShellHost>();

            return shellHost.ReleaseShellContextAsync(scope.ShellContext.Settings);
        });

        await context.WaitForHttpBackgroundJobsAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<IndexProfile> GetIndexProfileAsync(ShellScope scope)
    {
        var indexProfile = await scope.ServiceProvider.GetRequiredService<IIndexProfileStore>()
            .FindByIndexNameAndProviderAsync(IndexName, LuceneConstants.ProviderName);

        Assert.NotNull(indexProfile);

        return indexProfile;
    }

    private static IDocumentIndexManager GetDocumentIndexManager(ShellScope scope)
        => scope.ServiceProvider.GetRequiredKeyedService<IDocumentIndexManager>(LuceneConstants.ProviderName);

    private static async Task<string[]> GetIndexedContentItemIdsAsync(LuceneContext context)
    {
        var query = Uri.EscapeDataString("""{ "size": 100, "query": { "term": { "Content.ContentItem.ContentType": "Article" } } }""");

        var response = await context.Client.GetAsync($"api/lucene/content?indexName={IndexName}&query={query}", TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        var queryResults = await response.Content.ReadAsAsync<LuceneQueryResults>();

        return queryResults.Items
            .Select(item => JObject.FromObject(item).Deserialize<ContentItem>().ContentItemId)
            .ToArray();
    }
}
