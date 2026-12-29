using System.Text.Encodings.Web;
using System.Text.Json.Nodes;
using Elastic.Clients.Elasticsearch;
using Elastic.Transport;
using Fluid;
using Fluid.Values;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Elasticsearch;
using OrchardCore.Elasticsearch.Core.Models;
using OrchardCore.Elasticsearch.Core.Services;
using OrchardCore.Elasticsearch.Models;
using OrchardCore.Entities;
using OrchardCore.Extensions;
using OrchardCore.Indexing;
using OrchardCore.Indexing.Core;
using OrchardCore.Indexing.Core.Models;
using OrchardCore.Indexing.Models;
using OrchardCore.Json;
using OrchardCore.Liquid;
using OrchardCore.Locking.Distributed;
using OrchardCore.Modules;
using OrchardCore.Queries;
using OrchardCore.Tests.Utilities;
using YesSql;
using YesSql.Provider.Sqlite;
using YesSql.Serialization;
using YesSql.Sql;
using ISession = YesSql.ISession;

namespace OrchardCore.Tests.Modules.OrchardCore.Elasticsearch;

public sealed class ElasticsearchQuerySourceTests : IAsyncLifetime
{
    private IStore _store;
    private string _tempFilename;

    public async ValueTask InitializeAsync()
    {
        _tempFilename = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _store = await StoreFactory.CreateAndInitializeAsync(
            new Configuration().UseSqLite($"Data Source={_tempFilename};Cache=Shared"));

        var derivedOptions = new Mock<IOptions<JsonDerivedTypesOptions>>();
        derivedOptions.Setup(x => x.Value).Returns(new JsonDerivedTypesOptions());

        var configuration = new DocumentJsonSerializerOptionsConfiguration(derivedOptions.Object);
        var jsonOptions = new DocumentJsonSerializerOptions();
        configuration.Configure(jsonOptions);

        var jsonSerializerOptions = new Mock<IOptions<DocumentJsonSerializerOptions>>();
        jsonSerializerOptions.Setup(x => x.Value).Returns(jsonOptions);

        _store.Configuration.ContentSerializer = new DefaultContentJsonSerializer(jsonSerializerOptions.Object);

        await using var session = _store.CreateSession();
        var builder = new SchemaBuilder(_store.Configuration, await session.BeginTransactionAsync());

        await builder.CreateMapIndexTableAsync<ContentItemIndex>(table => table
            .Column<string>("ContentItemId", c => c.WithLength(26))
            .Column<string>("ContentItemVersionId", c => c.WithLength(26))
            .Column<bool>("Latest")
            .Column<bool>("Published")
            .Column<string>("ContentType", column => column.WithLength(ContentItemIndex.MaxContentTypeSize))
            .Column<DateTime>("ModifiedUtc", column => column.Nullable())
            .Column<DateTime>("PublishedUtc", column => column.Nullable())
            .Column<DateTime>("CreatedUtc", column => column.Nullable())
            .Column<string>("Owner", column => column.Nullable().WithLength(ContentItemIndex.MaxOwnerSize))
            .Column<string>("Author", column => column.Nullable().WithLength(ContentItemIndex.MaxAuthorSize))
            .Column<string>("DisplayText", column => column.Nullable().WithLength(ContentItemIndex.MaxDisplayTextSize))
        );

        await session.SaveChangesAsync();
        _store.RegisterIndexes<ContentItemIndexProvider>();
    }

    public ValueTask DisposeAsync()
    {
        _store?.Dispose();
        _store = null;

        TestFileHelper.TryDelete(_tempFilename);

        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task ExecuteQueryAsync_SourceDisabledPublishedIndex_ReturnsPublishedContentItemsInHitOrder()
    {
        await SeedContentItemAsync("item-a", "item-a-v1", published: true, latest: false, "Item A Published");
        await SeedContentItemAsync("item-a", "item-a-v2", published: false, latest: true, "Item A Draft");
        await SeedContentItemAsync("item-b", "item-b-v1", published: false, latest: true, "Item B Draft Only");
        await SeedContentItemAsync("item-c", "item-c-v1", published: true, latest: true, "Item C Published");

        var searchJson = CreateSearchResponseJson(
            new JsonObject { ["_index"] = "test-index", ["_id"] = "item-c", ["_score"] = 2.0 },
            new JsonObject { ["_index"] = "test-index", ["_id"] = "item-b", ["_score"] = 1.5 },
            new JsonObject { ["_index"] = "test-index", ["_id"] = "item-a", ["_score"] = 1.0 });

        await using var session = _store.CreateSession();
        var querySource = CreateQuerySource(searchJson, storeSourceData: false, indexLatest: false, session);
        var result = Assert.IsType<ElasticsearchQueryResults>(await querySource.ExecuteQueryAsync(CreateQuery(returnContentItems: true), new Dictionary<string, object>()));

        Assert.Equal(3, result.Count);
        var items = result.Items.Cast<ContentItem>().ToArray();
        Assert.Equal(["item-c-v1", "item-a-v1"], items.Select(x => x.ContentItemVersionId).ToArray());
    }

    [Fact]
    public async Task ExecuteQueryAsync_SourceDisabledLatestIndex_ReturnsLatestContentItems()
    {
        await SeedContentItemAsync("item-a", "item-a-v1", published: true, latest: false, "Item A Published");
        await SeedContentItemAsync("item-a", "item-a-v2", published: false, latest: true, "Item A Draft");
        await SeedContentItemAsync("item-b", "item-b-v1", published: false, latest: true, "Item B Draft Only");

        var searchJson = CreateSearchResponseJson(
            new JsonObject { ["_index"] = "test-index", ["_id"] = "item-a", ["_score"] = 2.0 },
            new JsonObject { ["_index"] = "test-index", ["_id"] = "item-b", ["_score"] = 1.0 });

        await using var session = _store.CreateSession();
        var querySource = CreateQuerySource(searchJson, storeSourceData: false, indexLatest: true, session);
        var result = Assert.IsType<ElasticsearchQueryResults>(await querySource.ExecuteQueryAsync(CreateQuery(returnContentItems: true), new Dictionary<string, object>()));

        Assert.Equal(2, result.Count);
        var items = result.Items.Cast<ContentItem>().ToArray();
        Assert.Equal(["item-a-v2", "item-b-v1"], items.Select(x => x.ContentItemVersionId).ToArray());
    }

    [Fact]
    public async Task ExecuteQueryAsync_MixedHitsWithAndWithoutVersionId_PreservesOrderAndResolvesEach()
    {
        await SeedContentItemAsync("item-a", "item-a-v1", published: false, latest: false, "Item A Historical");
        await SeedContentItemAsync("item-a", "item-a-v2", published: true, latest: true, "Item A Published");
        await SeedContentItemAsync("item-b", "item-b-v1", published: true, latest: true, "Item B Published");
        await SeedContentItemAsync("item-c", "item-c-v1", published: true, latest: true, "Item C Published");

        var searchJson = CreateSearchResponseJson(
            new JsonObject
            {
                ["_index"] = "test-index",
                ["_id"] = "item-b",
                ["_score"] = 3.0,
                ["_source"] = new JsonObject
                {
                    ["ContentItemId"] = "item-b",
                },
            },
            new JsonObject
            {
                ["_index"] = "test-index",
                ["_id"] = "item-a",
                ["_score"] = 2.0,
                ["_source"] = new JsonObject
                {
                    ["ContentItemId"] = "item-a",
                    ["ContentItemVersionId"] = "item-a-v1",
                },
            },
            new JsonObject
            {
                ["_index"] = "test-index",
                ["_id"] = "item-c",
                ["_score"] = 1.0,
                ["_source"] = new JsonObject
                {
                    ["ContentItemId"] = "item-c",
                    ["ContentItemVersionId"] = null,
                },
            });

        await using var session = _store.CreateSession();
        var querySource = CreateQuerySource(searchJson, storeSourceData: true, indexLatest: false, session);
        var result = Assert.IsType<ElasticsearchQueryResults>(await querySource.ExecuteQueryAsync(CreateQuery(returnContentItems: true), new Dictionary<string, object>()));

        Assert.Equal(3, result.Count);
        var items = result.Items.Cast<ContentItem>().ToArray();
        Assert.Equal(["item-b-v1", "item-a-v1", "item-c-v1"], items.Select(x => x.ContentItemVersionId).ToArray());
    }

    [Fact]
    public async Task ExecuteQueryAsync_FallbackHitMissingFromDatabase_SkipsMissingAndReturnsRemaining()
    {
        await SeedContentItemAsync("item-a", "item-a-v1", published: true, latest: true, "Item A Published");

        var searchJson = CreateSearchResponseJson(
            new JsonObject { ["_index"] = "test-index", ["_id"] = "missing-item", ["_score"] = 2.0 },
            new JsonObject { ["_index"] = "test-index", ["_id"] = "item-a", ["_score"] = 1.0 });

        await using var session = _store.CreateSession();
        var querySource = CreateQuerySource(searchJson, storeSourceData: false, indexLatest: false, session);
        var result = Assert.IsType<ElasticsearchQueryResults>(await querySource.ExecuteQueryAsync(CreateQuery(returnContentItems: true), new Dictionary<string, object>()));

        Assert.Equal(2, result.Count);
        var items = result.Items.Cast<ContentItem>().ToArray();
        Assert.Equal(["item-a-v1"], items.Select(x => x.ContentItemVersionId).ToArray());
    }

    [Fact]
    public async Task ExecuteQueryAsync_MixedHitsWithAndWithoutSourceInResponse_PreservesOrderAndAlignment()
    {
        await SeedContentItemAsync("item-a", "item-a-v1", published: true, latest: true, "Item A");
        await SeedContentItemAsync("item-b", "item-b-v1", published: true, latest: true, "Item B");
        await SeedContentItemAsync("item-c", "item-c-v1", published: false, latest: false, "Item C Historical");
        await SeedContentItemAsync("item-c", "item-c-v2", published: true, latest: true, "Item C Published");

        var searchJson = CreateSearchResponseJson(
            new JsonObject
            {
                ["_index"] = "test-index",
                ["_id"] = "item-a",
                ["_score"] = 3.0,
                ["_source"] = new JsonObject
                {
                    ["ContentItemId"] = "item-a",
                    ["ContentItemVersionId"] = "item-a-v1",
                },
            },
            new JsonObject
            {
                ["_index"] = "test-index",
                ["_id"] = "item-b",
                ["_score"] = 2.0,
            },
            new JsonObject
            {
                ["_index"] = "test-index",
                ["_id"] = "item-c",
                ["_score"] = 1.0,
                ["_source"] = new JsonObject
                {
                    ["ContentItemId"] = "item-c",
                    ["ContentItemVersionId"] = "item-c-v1",
                },
            });

        await using var session = _store.CreateSession();
        var querySource = CreateQuerySource(searchJson, storeSourceData: true, indexLatest: false, session);
        var result = Assert.IsType<ElasticsearchQueryResults>(await querySource.ExecuteQueryAsync(CreateQuery(returnContentItems: true), new Dictionary<string, object>()));

        Assert.Equal(3, result.Count);
        var items = result.Items.Cast<ContentItem>().ToArray();
        Assert.Equal(["item-a-v1", "item-b-v1", "item-c-v1"], items.Select(x => x.ContentItemVersionId).ToArray());
    }

    [Fact]
    public async Task ExecuteQueryAsync_FilteredSourceOmittingIds_FallsBackToHitId()
    {
        await SeedContentItemAsync("item-a", "item-a-v1", published: true, latest: false, "Item A Published");
        await SeedContentItemAsync("item-a", "item-a-v2", published: false, latest: true, "Item A Draft");
        await SeedContentItemAsync("item-b", "item-b-v1", published: true, latest: true, "Item B Published");

        var searchJson = CreateSearchResponseJson(
            new JsonObject
            {
                ["_index"] = "test-index",
                ["_id"] = "item-b",
                ["_score"] = 2.0,
                ["_source"] = new JsonObject
                {
                    ["Content"] = new JsonObject
                    {
                        ["ContentItem"] = new JsonObject
                        {
                            ["DisplayText"] = "Item B Published",
                        },
                    },
                },
            },
            new JsonObject
            {
                ["_index"] = "test-index",
                ["_id"] = "item-a",
                ["_score"] = 1.0,
                ["_source"] = new JsonObject
                {
                    ["Content"] = new JsonObject(),
                },
            });

        await using var session = _store.CreateSession();
        var querySource = CreateQuerySource(searchJson, storeSourceData: true, indexLatest: false, session);
        var result = Assert.IsType<ElasticsearchQueryResults>(await querySource.ExecuteQueryAsync(CreateQuery(returnContentItems: true), new Dictionary<string, object>()));

        Assert.Equal(2, result.Count);
        var items = result.Items.Cast<ContentItem>().ToArray();
        Assert.Equal(["item-b-v1", "item-a-v1"], items.Select(x => x.ContentItemVersionId).ToArray());
    }

    [Fact]
    public async Task ExecuteQueryAsync_FilteredSourceOmittingIdsOnNonContentIndex_SkipsHit()
    {
        await SeedContentItemAsync("item-a", "item-a-v1", published: true, latest: true, "Item A Published");

        var searchJson = CreateSearchResponseJson(
            new JsonObject
            {
                ["_index"] = "test-index",
                ["_id"] = "item-a",
                ["_score"] = 1.0,
                ["_source"] = new JsonObject
                {
                    ["Content"] = new JsonObject(),
                },
            });

        await using var session = _store.CreateSession();
        var querySource = CreateQuerySource(searchJson, storeSourceData: true, indexLatest: false, session, indexType: "Custom");
        var result = Assert.IsType<ElasticsearchQueryResults>(await querySource.ExecuteQueryAsync(CreateQuery(returnContentItems: true), new Dictionary<string, object>()));

        Assert.Equal(1, result.Count);
        Assert.Empty(result.Items);
    }

    private async Task SeedContentItemAsync(string contentItemId, string contentItemVersionId, bool published, bool latest, string displayText)
    {
        await using var session = _store.CreateSession();

        await session.SaveAsync(new ContentItem
        {
            ContentItemId = contentItemId,
            ContentItemVersionId = contentItemVersionId,
            ContentType = "Article",
            DisplayText = displayText,
            Published = published,
            Latest = latest,
        });

        await session.SaveChangesAsync();
    }

    private static ElasticsearchQuerySource CreateQuerySource(string searchResponseJson, bool storeSourceData, bool indexLatest, ISession session, string indexType = IndexingConstants.ContentsIndexSource)
    {
        var settings = new ElasticsearchClientSettings(
            new SingleNodePool(new Uri("http://localhost:9200")),
            new InMemoryRequestInvoker(
                Encoding.UTF8.GetBytes(searchResponseJson),
                statusCode: 200,
                headers: new Dictionary<string, IEnumerable<string>>
                {
                    ["x-elastic-product"] = ["Elasticsearch"],
                }));

        var indexManager = new ElasticsearchIndexManager(
            new ElasticsearchClient(settings),
            Options.Create(new ElasticsearchOptions()),
            [],
            Mock.Of<IClock>(),
            NullLogger<ElasticsearchIndexManager>.Instance,
            Mock.Of<IDistributedLock>());

        var queryService = new ElasticsearchQueryService(
            indexManager,
            NullLogger<ElasticsearchQueryService>.Instance);

        var indexProfile = new IndexProfile
        {
            Name = "test-index",
            IndexFullName = "test-index",
            ProviderName = ElasticsearchConstants.ProviderName,
            Type = indexType,
        };

        indexProfile.Put(new ElasticsearchIndexMetadata
        {
            StoreSourceData = storeSourceData,
            IndexMappings = new ElasticsearchIndexMap
            {
                KeyFieldName = nameof(ContentItem.ContentItemId),
            },
        });

        indexProfile.Put(new ContentIndexMetadata
        {
            IndexLatest = indexLatest,
        });

        var indexProfileStore = new Mock<IIndexProfileStore>();
        indexProfileStore.Setup(x => x.FindByNameAsync("test-index")).ReturnsAsync(indexProfile);

        var liquidTemplateManager = new Mock<ILiquidTemplateManager>();
        liquidTemplateManager
            .Setup(x => x.RenderStringAsync(
                It.IsAny<string>(),
                It.IsAny<TextEncoder>(),
                It.IsAny<object>(),
                It.IsAny<IEnumerable<KeyValuePair<string, FluidValue>>>()))
            .ReturnsAsync("""{ "query": { "match_all": {} } }""");

        return new ElasticsearchQuerySource(
            queryService,
            liquidTemplateManager.Object,
            indexProfileStore.Object,
            session,
            JavaScriptEncoder.Default,
            Options.Create(TemplateOptions.Default));
    }

    private static Query CreateQuery(bool returnContentItems)
    {
        var query = new Query
        {
            Name = "test-query",
            Source = ElasticsearchConstants.ProviderName,
            ReturnContentItems = returnContentItems,
        };

        query.Put(new ElasticsearchQueryMetadata
        {
            Index = "test-index",
            Template = """{ "query": { "match_all": {} } }""",
        });

        return query;
    }

    private static string CreateSearchResponseJson(params JsonObject[] hits)
    {
        var response = new JsonObject
        {
            ["took"] = 1,
            ["timed_out"] = false,
            ["_shards"] = new JsonObject
            {
                ["total"] = 1,
                ["successful"] = 1,
                ["skipped"] = 0,
                ["failed"] = 0,
            },
            ["hits"] = new JsonObject
            {
                ["total"] = new JsonObject
                {
                    ["value"] = hits.Length,
                    ["relation"] = "eq",
                },
                ["max_score"] = hits.Length > 0 ? 1.0 : null,
                ["hits"] = new JsonArray(hits),
            },
        };

        return response.ToJsonString();
    }
}
