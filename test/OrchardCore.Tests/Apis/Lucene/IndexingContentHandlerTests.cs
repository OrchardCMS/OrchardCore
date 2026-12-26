using System.Text.Json.Nodes;
using Lucene.Net.Index;
using Lucene.Net.Search;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.Contents.Indexing;
using OrchardCore.Entities;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Indexing;
using OrchardCore.Indexing.Core;
using OrchardCore.Indexing.Models;
using OrchardCore.Lucene;
using OrchardCore.Lucene.Core;
using OrchardCore.Lucene.Models;

namespace OrchardCore.Tests.Apis.Lucene;

public sealed class IndexingContentHandlerTests : IClassFixture<IndexingContentHandlerFixture>
{
    private const string DisplayTextFieldName = ContentIndexingConstants.DisplayTextKey + ContentIndexingConstants.KeywordKey;

    private readonly IndexingContentHandlerFixture _fixture;

    public IndexingContentHandlerTests(IndexingContentHandlerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task SaveDraft_PublishedContentItem_KeepsPublishedVersionInPublishedIndex()
    {
        var published = await CreateArticleAsync(VersionOptions.Published);
        var draft = await SaveDraftAsync(published.ContentItemId);

        Assert.NotEqual(published.ContentItemVersionId, draft.ContentItemVersionId);
        await AssertIndexedAsync(published.ContentItemId, published.ContentItemVersionId, draft.ContentItemVersionId);
    }

    [Fact]
    public async Task SaveDraft_SeveralContentItems_KeepsEachPublishedVersion()
    {
        // More content items than the handler loads at once.
        const int count = 250;

        var published = new List<ContentItem>();
        var drafts = new List<ContentItem>();

        await UsingContentManagerAsync(async contentManager =>
        {
            for (var i = 0; i < count; i++)
            {
                published.Add(await CreateArticleAsync(contentManager, VersionOptions.Published));
            }
        });

        await UsingContentManagerAsync(async contentManager =>
        {
            foreach (var contentItem in published)
            {
                drafts.Add(await SaveDraftAsync(contentManager, contentItem.ContentItemId));
            }
        });

        var contentItemIds = published.Select(x => x.ContentItemId).ToArray();

        Assert.Equal(
            published.Select(x => x.ContentItemVersionId).Order(),
            await GetIndexedVersionIdsAsync(IndexingContentHandlerFixture.PublishedIndexName, contentItemIds));

        Assert.Equal(
            drafts.Select(x => x.ContentItemVersionId).Order(),
            await GetIndexedVersionIdsAsync(IndexingContentHandlerFixture.LatestIndexName, contentItemIds));
    }

    [Fact]
    public async Task SaveDraft_UnpublishedContentItem_IndexesOnlyLatestVersion()
    {
        var draft = await CreateArticleAsync(VersionOptions.Draft);

        await SaveDraftAsync(draft.ContentItemId);

        await AssertIndexedAsync(draft.ContentItemId, publishedVersionId: null, draft.ContentItemVersionId);
    }

    [Fact]
    public async Task SaveDraft_NotVersionableContentItem_RemovesDocumentFromPublishedIndex()
    {
        var published = await CreateArticleAsync(VersionOptions.Published, IndexingContentHandlerFixture.NotVersionableContentType);
        var draft = await SaveDraftAsync(published.ContentItemId);

        // There is only one version, which isn't published anymore.
        Assert.Equal(published.ContentItemVersionId, draft.ContentItemVersionId);
        await AssertIndexedAsync(published.ContentItemId, publishedVersionId: null, draft.ContentItemVersionId);
    }

    [Fact]
    public async Task DiscardDraft_PublishedContentItem_IndexesPublishedVersion()
    {
        var published = await CreateArticleAsync(VersionOptions.Published);

        await SaveDraftAsync(published.ContentItemId);
        await UpdateAsync(published.ContentItemId, (contentManager, contentItem) => contentManager.DiscardDraftAsync(contentItem));

        await AssertIndexedAsync(published.ContentItemId, published.ContentItemVersionId, published.ContentItemVersionId);
    }

    [Fact]
    public async Task DiscardDraft_UnpublishedContentItem_RemovesDocument()
    {
        var draft = await CreateArticleAsync(VersionOptions.Draft);

        await UpdateAsync(draft.ContentItemId, (contentManager, contentItem) => contentManager.DiscardDraftAsync(contentItem));

        await AssertIndexedAsync(draft.ContentItemId, publishedVersionId: null, latestVersionId: null);
    }

    [Fact]
    public async Task SaveDraft_MissedByIndex_IsCaughtUp()
    {
        var published = await CreateArticleAsync(VersionOptions.Published);
        ContentItem draft = null;

        await CatchUpLatestIndexAsync();
        await UsingContentManagerAsync(async contentManager =>
        {
            draft = await contentManager.GetAsync(published.ContentItemId, VersionOptions.DraftRequired);
            await contentManager.SaveDraftAsync(draft);
        });
        await SetLatestVersionAsync(published);

        await AssertIndexedAsync(published.ContentItemId, published.ContentItemVersionId, published.ContentItemVersionId);

        await CatchUpLatestIndexAsync();

        await AssertIndexedAsync(published.ContentItemId, published.ContentItemVersionId, draft.ContentItemVersionId);
    }

    [Fact]
    public async Task DiscardDraft_MissedByIndex_IsCaughtUp()
    {
        var published = await CreateArticleAsync(VersionOptions.Published);
        var draft = await SaveDraftAsync(published.ContentItemId);

        await CatchUpLatestIndexAsync();
        await UpdateAsync(published.ContentItemId, (contentManager, contentItem) => contentManager.DiscardDraftAsync(contentItem));
        await SetLatestVersionAsync(draft);

        await AssertIndexedAsync(published.ContentItemId, published.ContentItemVersionId, draft.ContentItemVersionId);

        await CatchUpLatestIndexAsync();

        await AssertIndexedAsync(published.ContentItemId, published.ContentItemVersionId, published.ContentItemVersionId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Unpublish_PublishedContentItem_KeepsLatestVersionInLatestIndex(bool withDraft)
    {
        var published = await CreateArticleAsync(VersionOptions.Published);
        var latest = withDraft ? await SaveDraftAsync(published.ContentItemId) : published;

        await UpdateAsync(published.ContentItemId, (contentManager, contentItem) => contentManager.UnpublishAsync(contentItem));

        await AssertIndexedAsync(published.ContentItemId, publishedVersionId: null, latest.ContentItemVersionId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Remove_PublishedContentItem_RemovesDocument(bool withDraft)
    {
        var published = await CreateArticleAsync(VersionOptions.Published);

        if (withDraft)
        {
            await SaveDraftAsync(published.ContentItemId);
        }

        await UpdateAsync(published.ContentItemId, (contentManager, contentItem) => contentManager.RemoveAsync(contentItem));

        await AssertIndexedAsync(published.ContentItemId, publishedVersionId: null, latestVersionId: null);
    }

    [Fact]
    public async Task PublishThenSaveDraft_SameScope_IndexesBothVersions()
    {
        ContentItem published = null;
        ContentItem draft = null;

        await UsingContentManagerAsync(async contentManager =>
        {
            published = await CreateArticleAsync(contentManager, VersionOptions.Published);
            draft = await SaveDraftAsync(contentManager, published.ContentItemId);
        });

        await AssertIndexedAsync(published.ContentItemId, published.ContentItemVersionId, draft.ContentItemVersionId);
    }

    [Fact]
    public async Task DiscardDraftThenSaveDraft_SameScope_IndexesBothVersions()
    {
        var published = await CreateArticleAsync(VersionOptions.Published);
        var draft = await SaveDraftAsync(published.ContentItemId);

        await UsingContentManagerAsync(async contentManager =>
        {
            await contentManager.DiscardDraftAsync(await contentManager.GetAsync(published.ContentItemId, VersionOptions.Latest));
            draft = await SaveDraftAsync(contentManager, published.ContentItemId);
        });

        await AssertIndexedAsync(published.ContentItemId, published.ContentItemVersionId, draft.ContentItemVersionId);
    }

    [Fact]
    public async Task SaveDraftThenRemove_SameScope_RemovesDocument()
    {
        var published = await CreateArticleAsync(VersionOptions.Published);

        await UsingContentManagerAsync(async contentManager =>
        {
            Assert.True(await contentManager.RemoveAsync(await SaveDraftAsync(contentManager, published.ContentItemId)));
        });

        await AssertIndexedAsync(published.ContentItemId, publishedVersionId: null, latestVersionId: null);
    }

    [Fact]
    public async Task RemoveThenCreate_SameScope_IndexesNewContentItem()
    {
        var removed = await CreateArticleAsync(VersionOptions.Published);
        ContentItem created = null;

        await UsingContentManagerAsync(async contentManager =>
        {
            Assert.True(await contentManager.RemoveAsync(await contentManager.GetAsync(removed.ContentItemId, VersionOptions.Latest)));
            created = await CreateArticleAsync(contentManager, VersionOptions.Published, removed.ContentItemId);
        });

        await AssertIndexedAsync(removed.ContentItemId, created.ContentItemVersionId, created.ContentItemVersionId);
    }

    [Fact]
    public async Task SaveDraft_CanceledSession_KeepsIndexedVersion()
    {
        var published = await CreateArticleAsync(VersionOptions.Published);

        await _fixture.Context.UsingTenantScopeAsync(async scope =>
        {
            await SaveDraftAsync(scope.ServiceProvider.GetRequiredService<IContentManager>(), published.ContentItemId);
            await scope.ServiceProvider.GetRequiredService<YesSql.ISession>().CancelAsync();
        });

        await AssertIndexedAsync(published.ContentItemId, published.ContentItemVersionId, published.ContentItemVersionId);
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, false, true)]
    [InlineData(true, true, true)]
    [InlineData(true, true, false)]
    public async Task Import_ExistingVersion_IndexesImportedData(bool withDraft, bool importDraft, bool importAsPublished)
    {
        var published = await CreateArticleAsync(VersionOptions.Published);
        var draft = withDraft ? await SaveDraftAsync(published.ContentItemId) : null;
        var imported = importDraft ? draft : published;

        await ImportAsync(imported, "Imported", importAsPublished);

        await AssertIndexedAsync(
            published.ContentItemId,
            importAsPublished ? imported.ContentItemVersionId : published.ContentItemVersionId,
            imported.ContentItemVersionId);

        Assert.Equal(
            [importAsPublished ? "Imported" : "Article"],
            await GetIndexedValuesAsync(IndexingContentHandlerFixture.PublishedIndexName, DisplayTextFieldName, published.ContentItemId));

        Assert.Equal(
            ["Imported"],
            await GetIndexedValuesAsync(IndexingContentHandlerFixture.LatestIndexName, DisplayTextFieldName, published.ContentItemId));
    }

    [Fact]
    public async Task Import_ExistingVersionWithDraftMissedByIndex_IsCaughtUp()
    {
        var published = await CreateArticleAsync(VersionOptions.Published);
        var draft = await SaveDraftAsync(published.ContentItemId);

        await CatchUpLatestIndexAsync();
        await ImportAsync(published, "Imported", published: true);
        await SetLatestVersionAsync(draft);

        await AssertIndexedAsync(published.ContentItemId, published.ContentItemVersionId, draft.ContentItemVersionId);

        await CatchUpLatestIndexAsync();

        await AssertIndexedAsync(published.ContentItemId, published.ContentItemVersionId, published.ContentItemVersionId);
    }

    private Task UsingContentManagerAsync(Func<IContentManager, Task> execute)
        => _fixture.Context.UsingTenantScopeAsync(scope => execute(scope.ServiceProvider.GetRequiredService<IContentManager>()));

    private Task UpdateAsync(string contentItemId, Func<IContentManager, ContentItem, Task> updateAsync)
        => UsingContentManagerAsync(async contentManager => await updateAsync(contentManager, await contentManager.GetAsync(contentItemId, VersionOptions.Latest)));

    private async Task<ContentItem> CreateArticleAsync(VersionOptions options, string contentType = IndexingContentHandlerFixture.VersionableContentType)
    {
        ContentItem contentItem = null;

        await UsingContentManagerAsync(async contentManager => contentItem = await CreateArticleAsync(contentManager, options, contentType: contentType));

        return contentItem;
    }

    private static async Task<ContentItem> CreateArticleAsync(IContentManager contentManager, VersionOptions options, string contentItemId = null, string contentType = IndexingContentHandlerFixture.VersionableContentType)
    {
        var contentItem = await contentManager.NewAsync(contentType);
        contentItem.ContentItemId = contentItemId ?? contentItem.ContentItemId;
        contentItem.DisplayText = "Article";

        Assert.True(await contentManager.CreateAsync(contentItem, options));

        return contentItem;
    }

    private async Task<ContentItem> SaveDraftAsync(string contentItemId)
    {
        ContentItem contentItem = null;

        await UsingContentManagerAsync(async contentManager => contentItem = await SaveDraftAsync(contentManager, contentItemId));

        return contentItem;
    }

    // Saves a draft like the editor of a content item.
    private static async Task<ContentItem> SaveDraftAsync(IContentManager contentManager, string contentItemId)
    {
        var contentItem = await contentManager.GetAsync(contentItemId, VersionOptions.DraftRequired);
        contentItem.DisplayText = "Draft";

        await contentManager.UpdateAsync(contentItem);
        await contentManager.SaveDraftAsync(contentItem);

        return contentItem;
    }

    // Imports a version that exists, with another display text, like a deployment plan or a recipe.
    private Task ImportAsync(ContentItem contentItem, string displayText, bool published)
    {
        var imported = JObject.FromObject(contentItem);
        imported[nameof(ContentItem.DisplayText)] = displayText;
        imported[nameof(ContentItem.Published)] = published;
        imported[nameof(ContentItem.Latest)] = true;

        return UsingContentManagerAsync(contentManager => contentManager.ImportAsync([imported.ToObject<ContentItem>()]));
    }

    // The indexes are updated at the end of the scope that changes a content item. Setting the previous version again gives
    // the index of another server, which missed the change.
    private Task SetLatestVersionAsync(ContentItem contentItem)
        => _fixture.Context.UsingTenantScopeAsync(async scope =>
        {
            var indexProfile = await GetIndexProfileAsync(scope, IndexingContentHandlerFixture.LatestIndexName);
            var documentIndexManager = scope.ServiceProvider.GetRequiredKeyedService<IDocumentIndexManager>(LuceneConstants.ProviderName);

            Assert.True(await documentIndexManager.AddOrUpdateDocumentsAsync(indexProfile, [new ContentItemDocumentIndex(contentItem.ContentItemId, contentItem.ContentItemVersionId)]));
        });

    private Task CatchUpLatestIndexAsync()
        => _fixture.Context.UsingTenantScopeAsync(async scope =>
        {
            var indexProfile = await GetIndexProfileAsync(scope, IndexingContentHandlerFixture.LatestIndexName);

            await scope.ServiceProvider.GetRequiredService<ContentIndexingService>().ProcessRecordsAsync([indexProfile.Id]);
        });

    private async Task AssertIndexedAsync(string contentItemId, string publishedVersionId, string latestVersionId)
    {
        var publishedVersionIds = await GetIndexedVersionIdsAsync(IndexingContentHandlerFixture.PublishedIndexName, contentItemId);
        var latestVersionIds = await GetIndexedVersionIdsAsync(IndexingContentHandlerFixture.LatestIndexName, contentItemId);

        Assert.Equal((publishedVersionId, latestVersionId), (publishedVersionIds.SingleOrDefault(), latestVersionIds.SingleOrDefault()));
    }

    private Task<string[]> GetIndexedVersionIdsAsync(string indexName, params string[] contentItemIds)
        => GetIndexedValuesAsync(indexName, ContentIndexingConstants.ContentItemVersionIdKey, contentItemIds);

    private async Task<string[]> GetIndexedValuesAsync(string indexName, string fieldName, params string[] contentItemIds)
    {
        string[] values = [];

        await _fixture.Context.UsingTenantScopeAsync(async scope =>
        {
            var indexProfile = await GetIndexProfileAsync(scope, indexName);
            var keyFieldName = indexProfile.GetOrCreate<LuceneIndexMetadata>().IndexMappings.KeyFieldName;

            await scope.ServiceProvider.GetRequiredService<ILuceneIndexStore>().SearchAsync(indexProfile, searcher =>
            {
                values = contentItemIds
                    .SelectMany(id => searcher.Search(new TermQuery(new Term(keyFieldName, id)), 10).ScoreDocs)
                    .Select(x => searcher.Doc(x.Doc).Get(fieldName))
                    .Order()
                    .ToArray();

                return Task.CompletedTask;
            });
        });

        return values;
    }

    private static async Task<IndexProfile> GetIndexProfileAsync(ShellScope scope, string indexName)
    {
        var indexProfile = await scope.ServiceProvider.GetRequiredService<IIndexProfileStore>()
            .FindByIndexNameAndProviderAsync(indexName, LuceneConstants.ProviderName);

        Assert.NotNull(indexProfile);

        return indexProfile;
    }
}

/// <summary>
/// A site with an index of the published versions, and one of the latest versions. The tests share it, as each one creates
/// its own content items.
/// </summary>
public sealed class IndexingContentHandlerFixture : IAsyncLifetime
{
    public const string PublishedIndexName = "PublishedIndex";
    public const string LatestIndexName = "LatestIndex";
    public const string VersionableContentType = "VersionableArticle";
    public const string NotVersionableContentType = "NotVersionableArticle";

    public LuceneContext Context { get; } = new();

    public async ValueTask InitializeAsync()
    {
        await Context.InitializeAsync();
        await Context.WaitForHttpBackgroundJobsAsync(TestContext.Current.CancellationToken);

        await Context.UsingTenantScopeAsync(async scope =>
        {
            var contentDefinitionManager = scope.ServiceProvider.GetRequiredService<IContentDefinitionManager>();

            await contentDefinitionManager.AlterTypeDefinitionAsync(VersionableContentType, type => type.Versionable());
            await contentDefinitionManager.AlterTypeDefinitionAsync(NotVersionableContentType, type => type.Versionable(false));
        });

        await CreateIndexAsync(PublishedIndexName, indexLatest: false);
        await CreateIndexAsync(LatestIndexName, indexLatest: true);
    }

    public ValueTask DisposeAsync()
    {
        Context.Dispose();

        return ValueTask.CompletedTask;
    }

    private Task CreateIndexAsync(string indexName, bool indexLatest)
        => Context.UsingTenantScopeAsync(async scope =>
        {
            var indexProfileManager = scope.ServiceProvider.GetRequiredService<IIndexProfileManager>();

            var indexProfile = await indexProfileManager.NewAsync(LuceneConstants.ProviderName, IndexingConstants.ContentsIndexSource, new JsonObject
            {
                ["Name"] = indexName,
                ["IndexName"] = indexName,
                ["IndexLatest"] = indexLatest,
                ["IndexedContentTypes"] = new JsonArray(VersionableContentType, NotVersionableContentType),
            });

            await indexProfileManager.CreateAsync(indexProfile);

            Assert.True(await scope.ServiceProvider.GetRequiredKeyedService<IIndexManager>(LuceneConstants.ProviderName).CreateAsync(indexProfile));
        });
}
