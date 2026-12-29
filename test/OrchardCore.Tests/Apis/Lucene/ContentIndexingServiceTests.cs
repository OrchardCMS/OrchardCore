using System.Text.Json;
using System.Text.Json.Nodes;
using Lucene.Net.Index;
using Lucene.Net.Search;
using OrchardCore.ContentLocalization.Models;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.Entities;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Indexing;
using OrchardCore.Indexing.Core;
using OrchardCore.Indexing.Models;
using OrchardCore.Localization;
using OrchardCore.Lucene;
using OrchardCore.Lucene.Core;
using OrchardCore.Lucene.Models;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Tests.Localization;

namespace OrchardCore.Tests.Apis.Lucene;

public class ContentIndexingServiceTests
{
    private const string PublishedIndexName = "ArticleIndex";
    private const string LatestIndexName = "LatestArticleIndex";
    private const string FrenchIndexName = "FrenchArticleIndex";
    private const string EnglishIndexName = "EnglishArticleIndex";

    [Fact]
    public async Task ProcessRecordsAsync_MissedDeletion_RemovesDocument()
    {
        using var context = await CreateContextAsync();
        var contentItemId = await CreateArticleAsync(context);

        await ProcessRecordsAsync(context, PublishedIndexName);

        await UpdateContentItemAsync(context, contentItemId, (contentManager, contentItem) => contentManager.RemoveAsync(contentItem));
        await AddDocumentAsync(context, PublishedIndexName, contentItemId);

        Assert.True(await IsIndexedAsync(context, PublishedIndexName, contentItemId));

        await ProcessRecordsAsync(context, PublishedIndexName);

        Assert.False(await IsIndexedAsync(context, PublishedIndexName, contentItemId));
    }

    [Fact]
    public async Task ProcessRecordsAsync_MissedUnpublishing_RemovesDocumentFromPublishedIndexOnly()
    {
        using var context = await CreateContextAsync();
        await CreateLatestIndexAsync(context);

        var contentItemId = await CreateArticleAsync(context);

        await ProcessRecordsAsync(context, PublishedIndexName, LatestIndexName);

        await UpdateContentItemAsync(context, contentItemId, (contentManager, contentItem) => contentManager.UnpublishAsync(contentItem));
        await AddDocumentAsync(context, PublishedIndexName, contentItemId);

        Assert.True(await IsIndexedAsync(context, PublishedIndexName, contentItemId));
        Assert.True(await IsIndexedAsync(context, LatestIndexName, contentItemId));

        await ProcessRecordsAsync(context, PublishedIndexName, LatestIndexName);

        Assert.False(await IsIndexedAsync(context, PublishedIndexName, contentItemId));
        Assert.True(await IsIndexedAsync(context, LatestIndexName, contentItemId));
    }

    [Fact]
    public async Task ProcessRecordsAsync_ContentItemCreatedAgainAfterDeletion_KeepsDocument()
    {
        using var context = await CreateContextAsync();
        var contentItemId = await CreateArticleAsync(context);

        await ProcessRecordsAsync(context, PublishedIndexName);

        await UpdateContentItemAsync(context, contentItemId, (contentManager, contentItem) => contentManager.RemoveAsync(contentItem));
        await CreateArticleAsync(context, contentItemId);

        await ProcessRecordsAsync(context, PublishedIndexName);

        Assert.True(await IsIndexedAsync(context, PublishedIndexName, contentItemId));
    }

    [Fact]
    public async Task ProcessRecordsAsync_ImportRemovesDraftOfPublishedContentItem_KeepsDocument()
    {
        using var context = await CreateContextAsync();

        await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<IContentDefinitionManager>()
            .AlterTypeDefinitionAsync("Article", type => type.Draftable().Versionable()));

        var contentItemId = await CreateArticleAsync(context);
        JsonObject importedVersion = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var contentManager = scope.ServiceProvider.GetRequiredService<IContentManager>();

            importedVersion = JObject.FromObject(await contentManager.GetAsync(contentItemId, VersionOptions.Published));
            importedVersion[nameof(ContentItem.DisplayText)] = "Imported article";

            var draft = await contentManager.GetAsync(contentItemId, VersionOptions.DraftRequired);
            await contentManager.UpdateAsync(draft);
            await contentManager.SaveDraftAsync(draft);
        });

        await ProcessRecordsAsync(context, PublishedIndexName);

        await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<IContentManager>()
            .ImportAsync([importedVersion.Deserialize<ContentItem>()]));

        // Removing the draft creates the last task of the content item, which is still published.
        var task = Assert.Single(await GetUnprocessedTasksAsync(context, PublishedIndexName));
        Assert.Equal(contentItemId, task.RecordId);
        Assert.Equal(RecordIndexingTaskTypes.Delete, task.Type);

        await ProcessRecordsAsync(context, PublishedIndexName);

        Assert.True(await IsIndexedAsync(context, PublishedIndexName, contentItemId));
    }

    [Theory]
    [InlineData("fr-FR", "en-US")]
    [InlineData("en-US", "fr-FR")]
    public async Task ProcessRecordsAsync_ContentItemWithoutCulture_UsesDefaultCultureOfSite(string publishingCulture, string processingCulture)
    {
        using var context = await CreateContextAsync();

        await TenantLocalizationTestHelper.EnableLocalizationAsync(context, ["fr-FR", "en-US"]);
        await CreateIndexAsync(context, FrenchIndexName, new JsonObject { ["Culture"] = "fr-FR" });
        await CreateIndexAsync(context, EnglishIndexName, new JsonObject { ["Culture"] = "en-US" });

        string contentItemId;

        using (CultureScope.Create(publishingCulture))
        {
            contentItemId = await CreateArticleAsync(context);
        }

        Assert.True(await IsIndexedAsync(context, FrenchIndexName, contentItemId));
        Assert.False(await IsIndexedAsync(context, EnglishIndexName, contentItemId));

        // The background task runs in the culture of the server.
        using (CultureScope.Create(processingCulture))
        {
            await ProcessRecordsAsync(context, FrenchIndexName, EnglishIndexName);
        }

        Assert.True(await IsIndexedAsync(context, FrenchIndexName, contentItemId));
        Assert.False(await IsIndexedAsync(context, EnglishIndexName, contentItemId));
    }

    [Fact]
    public async Task ProcessRecordsAsync_SiteWithoutDefaultCulture_UsesCultureOfSystem()
    {
        using var context = await CreateContextAsync();

        string systemCulture = null;
        await context.UsingTenantScopeAsync(async scope =>
            systemCulture = await scope.ServiceProvider.GetRequiredService<ILocalizationService>().GetDefaultCultureAsync());

        await CreateIndexAsync(context, EnglishIndexName, new JsonObject { ["Culture"] = systemCulture });

        using (CultureScope.Create("ja-JP"))
        {
            var contentItemId = await CreateArticleAsync(context);

            Assert.True(await IsIndexedAsync(context, EnglishIndexName, contentItemId));

            await ProcessRecordsAsync(context, EnglishIndexName);

            Assert.True(await IsIndexedAsync(context, EnglishIndexName, contentItemId));
        }
    }

    [Fact]
    public async Task ProcessRecordsAsync_ContentItemWithCulture_UsesCultureOfContentItem()
    {
        using var context = await CreateContextAsync();

        await TenantLocalizationTestHelper.EnableLocalizationAsync(context, ["fr-FR", "en-US"], "OrchardCore.ContentLocalization");
        await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<IContentDefinitionManager>()
            .AlterTypeDefinitionAsync("Article", type => type.WithPart(nameof(LocalizationPart))));
        await CreateIndexAsync(context, FrenchIndexName, new JsonObject { ["Culture"] = "fr-FR" });
        await CreateIndexAsync(context, EnglishIndexName, new JsonObject { ["Culture"] = "en-US" });

        using (CultureScope.Create("fr-FR"))
        {
            var contentItemId = await CreateArticleAsync(context, culture: "en-US");

            Assert.True(await IsIndexedAsync(context, EnglishIndexName, contentItemId));
            Assert.False(await IsIndexedAsync(context, FrenchIndexName, contentItemId));

            await ProcessRecordsAsync(context, FrenchIndexName, EnglishIndexName);

            Assert.True(await IsIndexedAsync(context, EnglishIndexName, contentItemId));
            Assert.False(await IsIndexedAsync(context, FrenchIndexName, contentItemId));
        }
    }

    [Fact]
    public async Task ProcessRecordsAsync_OnlyDeletions_ProcessesEachTaskOnce()
    {
        using var context = await CreateContextAsync();
        var contentItemId = await CreateArticleAsync(context);

        await ProcessRecordsAsync(context, PublishedIndexName);

        Assert.Empty(await GetUnprocessedTasksAsync(context, PublishedIndexName));

        await UpdateContentItemAsync(context, contentItemId, (contentManager, contentItem) => contentManager.RemoveAsync(contentItem));

        var task = Assert.Single(await GetUnprocessedTasksAsync(context, PublishedIndexName));
        Assert.Equal(contentItemId, task.RecordId);
        Assert.Equal(RecordIndexingTaskTypes.Delete, task.Type);

        await ProcessRecordsAsync(context, PublishedIndexName);

        Assert.Empty(await GetUnprocessedTasksAsync(context, PublishedIndexName));
    }

    [Fact]
    public async Task ProcessRecordsAsync_ResetIndex_RemovesDocumentOfProcessedDeletion()
    {
        using var context = await CreateContextAsync();
        var contentItemId = await CreateArticleAsync(context);

        await UpdateContentItemAsync(context, contentItemId, (contentManager, contentItem) => contentManager.RemoveAsync(contentItem));
        await ProcessRecordsAsync(context, PublishedIndexName);
        await AddDocumentAsync(context, PublishedIndexName, contentItemId);
        await ProcessRecordsAsync(context, PublishedIndexName);

        // The task of the deletion was already processed, so it's not processed again until the index is reset.
        Assert.True(await IsIndexedAsync(context, PublishedIndexName, contentItemId));

        await context.UsingTenantScopeAsync(async scope =>
        {
            var indexProfile = await GetIndexProfileAsync(scope, PublishedIndexName);

            await scope.ServiceProvider.GetRequiredService<IIndexProfileManager>().ResetAsync(indexProfile);
        });

        await ProcessRecordsAsync(context, PublishedIndexName);

        Assert.False(await IsIndexedAsync(context, PublishedIndexName, contentItemId));
    }

    private static async Task<LuceneContext> CreateContextAsync()
    {
        var context = new LuceneContext();
        await context.InitializeAsync();
        await context.WaitForHttpBackgroundJobsAsync(TestContext.Current.CancellationToken);

        return context;
    }

    private static Task CreateLatestIndexAsync(LuceneContext context)
        => CreateIndexAsync(context, LatestIndexName, new JsonObject { ["IndexLatest"] = true });

    private static Task CreateIndexAsync(LuceneContext context, string indexName, JsonObject properties)
        => context.UsingTenantScopeAsync(async scope =>
        {
            var indexProfileManager = scope.ServiceProvider.GetRequiredService<IIndexProfileManager>();

            properties["Name"] = indexName;
            properties["IndexName"] = indexName;
            properties["IndexedContentTypes"] = new JsonArray("Article");

            var indexProfile = await indexProfileManager.NewAsync(LuceneConstants.ProviderName, IndexingConstants.ContentsIndexSource, properties);

            await indexProfileManager.CreateAsync(indexProfile);

            Assert.True(await scope.ServiceProvider.GetRequiredKeyedService<IIndexManager>(LuceneConstants.ProviderName).CreateAsync(indexProfile));
        });

    private static async Task<string> CreateArticleAsync(LuceneContext context, string contentItemId = null, string culture = null)
    {
        await context.UsingTenantScopeAsync(async scope =>
        {
            var contentManager = scope.ServiceProvider.GetRequiredService<IContentManager>();

            var contentItem = await contentManager.NewAsync("Article");
            contentItem.ContentItemId = contentItemId ?? contentItem.ContentItemId;
            contentItem.DisplayText = "Article";

            if (culture is not null)
            {
                contentItem.Alter<LocalizationPart>(part => part.Culture = culture);
            }

            await contentManager.CreateAsync(contentItem, VersionOptions.Published);

            contentItemId = contentItem.ContentItemId;
        });

        return contentItemId;
    }

    private static Task UpdateContentItemAsync(LuceneContext context, string contentItemId, Func<IContentManager, ContentItem, Task<bool>> updateAsync)
        => context.UsingTenantScopeAsync(async scope =>
        {
            var contentManager = scope.ServiceProvider.GetRequiredService<IContentManager>();

            Assert.True(await updateAsync(contentManager, await contentManager.GetAsync(contentItemId, VersionOptions.Latest)));
        });

    // The index is updated at the end of the scope that changes a content item. Adding the document back gives the index
    // of another server, which missed the change.
    private static Task AddDocumentAsync(LuceneContext context, string indexName, string contentItemId)
        => context.UsingTenantScopeAsync(async scope =>
        {
            var indexProfile = await GetIndexProfileAsync(scope, indexName);

            Assert.True(await GetDocumentIndexManager(scope).AddOrUpdateDocumentsAsync(indexProfile, [new ContentItemDocumentIndex(contentItemId, "version")]));
        });

    private static Task ProcessRecordsAsync(LuceneContext context, params string[] indexNames)
        => context.UsingTenantScopeAsync(async scope =>
        {
            var indexIds = new List<string>();

            foreach (var indexName in indexNames)
            {
                indexIds.Add((await GetIndexProfileAsync(scope, indexName)).Id);
            }

            await scope.ServiceProvider.GetRequiredService<ContentIndexingService>().ProcessRecordsAsync(indexIds);
        });

    private static async Task<bool> IsIndexedAsync(LuceneContext context, string indexName, string contentItemId)
    {
        var count = 0;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var indexProfile = await GetIndexProfileAsync(scope, indexName);
            var keyFieldName = indexProfile.GetOrCreate<LuceneIndexMetadata>().IndexMappings.KeyFieldName;

            await scope.ServiceProvider.GetRequiredService<ILuceneIndexStore>().SearchAsync(indexProfile, searcher =>
            {
                count = searcher.Search(new TermQuery(new Term(keyFieldName, contentItemId)), 10).TotalHits;

                return Task.CompletedTask;
            });
        });

        return count > 0;
    }

    private static async Task<RecordIndexingTask[]> GetUnprocessedTasksAsync(LuceneContext context, string indexName)
    {
        RecordIndexingTask[] tasks = [];

        await context.UsingTenantScopeAsync(async scope =>
        {
            var lastTaskId = await GetDocumentIndexManager(scope).GetLastTaskIdAsync(await GetIndexProfileAsync(scope, indexName));

            tasks = (await scope.ServiceProvider.GetRequiredService<IIndexingTaskManager>()
                .GetIndexingTasksAsync(lastTaskId, 100, IndexingConstants.ContentsIndexSource)).ToArray();
        });

        return tasks;
    }

    private static async Task<IndexProfile> GetIndexProfileAsync(ShellScope scope, string indexName)
    {
        var indexProfile = await scope.ServiceProvider.GetRequiredService<IIndexProfileStore>()
            .FindByIndexNameAndProviderAsync(indexName, LuceneConstants.ProviderName);

        Assert.NotNull(indexProfile);

        return indexProfile;
    }

    private static IDocumentIndexManager GetDocumentIndexManager(ShellScope scope)
        => scope.ServiceProvider.GetRequiredKeyedService<IDocumentIndexManager>(LuceneConstants.ProviderName);
}
