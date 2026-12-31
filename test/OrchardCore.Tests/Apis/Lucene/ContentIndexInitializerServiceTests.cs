using System.Text.Json;
using System.Text.Json.Nodes;
using Lucene.Net.Index;
using Lucene.Net.Search;
using OrchardCore.ContentManagement;
using OrchardCore.Entities;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Indexing;
using OrchardCore.Indexing.Core;
using OrchardCore.Indexing.Models;
using OrchardCore.Lucene;
using OrchardCore.Lucene.Core;
using OrchardCore.Lucene.Models;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.Apis.Lucene;

public class ContentIndexInitializerServiceTests
{
    private const string IndexName = "ArticleIndex";

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TenantStart_UnprocessedIndexingTask_UpdatesIndex(bool startedByRequest)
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

        await RestartTenantAsync(context, startedByRequest);

        Assert.Contains(contentItemId, await GetIndexedContentItemIdsAsync(context));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TenantStart_MissingIndex_CreatesAndFillsIndex(bool startedByRequest)
    {
        using var context = new LuceneContext();
        await context.InitializeAsync();
        await context.WaitForHttpBackgroundJobsAsync(TestContext.Current.CancellationToken);

        var contentItemIds = await GetIndexedContentItemIdsAsync(context);

        Assert.NotEmpty(contentItemIds);

        // The id of the last task that the index processed isn't stored with the files of the index, so it remains.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var indexProfile = await GetIndexProfileAsync(scope);
            var indexManager = scope.ServiceProvider.GetRequiredKeyedService<IIndexManager>(LuceneConstants.ProviderName);

            await scope.ServiceProvider.GetRequiredService<ContentIndexingService>().ProcessRecordsForAllIndexesAsync();
            await indexManager.DeleteAsync(indexProfile);

            Assert.False(await indexManager.ExistsAsync(indexProfile.IndexFullName));
            Assert.NotEqual(0, await GetDocumentIndexManager(scope).GetLastTaskIdAsync(indexProfile));
        });

        await RestartTenantAsync(context, startedByRequest);

        Assert.Equal(contentItemIds.Order(), (await GetIndexedContentItemIdsAsync(context)).Order());
    }

    [Fact]
    public async Task TenantStart_MissedDeletion_RemovesDocument()
    {
        using var context = new LuceneContext();
        await context.InitializeAsync();
        await context.WaitForHttpBackgroundJobsAsync(TestContext.Current.CancellationToken);

        var contentItemId = (await GetIndexedContentItemIdsAsync(context))[0];

        await context.UsingTenantScopeAsync(async scope =>
        {
            var contentManager = scope.ServiceProvider.GetRequiredService<IContentManager>();

            await contentManager.RemoveAsync(await contentManager.GetAsync(contentItemId, VersionOptions.Latest));
        });

        // The document is removed at the end of the scope that deletes the content item. Add it back to get the index of
        // another server, which didn't process the indexing task of the deletion.
        await context.UsingTenantScopeAsync(async scope =>
            Assert.True(await GetDocumentIndexManager(scope).AddOrUpdateDocumentsAsync(await GetIndexProfileAsync(scope), [new ContentItemDocumentIndex(contentItemId, "version")])));

        Assert.Equal(1, await CountDocumentsAsync(context, contentItemId));

        await RestartTenantAsync(context, startedByRequest: true);

        Assert.Equal(0, await CountDocumentsAsync(context, contentItemId));
    }

    // Releases the tenant, then starts it with a request, or in the background as a background task does.
    private static async Task RestartTenantAsync(LuceneContext context, bool startedByRequest)
    {
        await context.UsingTenantScopeAsync(scope =>
        {
            var shellHost = scope.ServiceProvider.GetRequiredService<IShellHost>();

            return shellHost.ReleaseShellContextAsync(scope.ShellContext.Settings);
        });

        if (startedByRequest)
        {
            using var response = await context.Client.GetAsync("", TestContext.Current.CancellationToken);
        }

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

    private static async Task<int> CountDocumentsAsync(LuceneContext context, string contentItemId)
    {
        var count = 0;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var indexProfile = await GetIndexProfileAsync(scope);
            var keyFieldName = indexProfile.GetOrCreate<LuceneIndexMetadata>().IndexMappings.KeyFieldName;

            await scope.ServiceProvider.GetRequiredService<ILuceneIndexStore>().SearchAsync(indexProfile, searcher =>
            {
                count = searcher.Search(new TermQuery(new Term(keyFieldName, contentItemId)), 10).TotalHits;

                return Task.CompletedTask;
            });
        });

        return count;
    }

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
