using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Moq;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Builders;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Contents;
using OrchardCore.Contents.Services;
using OrchardCore.Contents.ViewModels;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.Entities;
using OrchardCore.Lists.Indexes;
using OrchardCore.Lists.Models;
using OrchardCore.Settings;
using OrchardCore.Taxonomies.Indexing;
using OrchardCore.Taxonomies.Services;
using OrchardCore.Taxonomies.Settings;
using OrchardCore.Taxonomies.ViewModels;
using YesSql;
using YesSql.Filters.Query;
using YesSql.Indexes;
using YesSql.Provider.Sqlite;
using YesSql.Sql;
using ContentMigrations = OrchardCore.ContentManagement.Records.Migrations;

namespace OrchardCore.Tests.Modules.OrchardCore.Contents;

/// <summary>
/// Runs the filters of the contents admin list on a database. ContentItemIndex and ContainedPartIndex declare a single record per
/// document, so YesSql doesn't group the matches by document when a query only joins such indexes, which lets a page stop early. That
/// must not make a content item appear twice or the pages disagree with the count, and a filter joining another index stays grouped.
/// </summary>
public class ContentsAdminListDuplicatesTests : IAsyncLifetime
{
    private const string TaxonomyId = "taxonomy";
    private const string ListId = "list";

    // From the most recently modified: A and C have several terms of the taxonomy, so they have several records in TaxonomyIndex.
    // A, C and E are in a list.
    private static readonly (string Name, string[] Terms)[] s_items =
    [
        ("A", ["t1", "t2"]),
        ("B", ["t1"]),
        ("C", ["t1", "t2", "t3"]),
        ("D", ["t2"]),
        ("E", []),
    ];

    private readonly QueryLogger _logger = new();
    private IStore _store;
    private string _tempFilename;

    public async ValueTask InitializeAsync()
    {
        _tempFilename = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        var configuration = new Configuration().UseSqLite($"Data Source={_tempFilename};Cache=Shared");
        configuration.Logger = _logger;
        _store = await StoreFactory.CreateAndInitializeAsync(configuration);

        await using (var session = _store.CreateSession())
        {
            var schemaBuilder = new SchemaBuilder(_store.Configuration, await session.BeginTransactionAsync());
            await new ContentMigrations(Mock.Of<IContentDefinitionManager>()) { SchemaBuilder = schemaBuilder }.CreateAsync();
            await schemaBuilder.CreateMapIndexTableAsync<TaxonomyIndex>(table => table
                .Column<string>("TaxonomyContentItemId", column => column.WithLength(26))
                .Column<string>("ContentItemId", column => column.WithLength(26))
                .Column<string>("ContentType", column => column.WithLength(255))
                .Column<string>("ContentPart", column => column.WithLength(255))
                .Column<string>("ContentField", column => column.WithLength(255))
                .Column<string>("TermContentItemId", column => column.WithLength(26))
                .Column<bool>("Published")
                .Column<bool>("Latest"));
            await schemaBuilder.CreateMapIndexTableAsync<ContainedPartIndex>(table => table
                .Column<string>("ContentItemId", column => column.WithLength(26))
                .Column<string>("ListContentItemId", column => column.WithLength(26))
                .Column<string>("DisplayText", column => column.WithLength(ContainedPartIndex.MaxDisplayTextSize))
                .Column<int>("Order")
                .Column<string>("ListContentType")
                .Column<bool>("Published")
                .Column<bool>("Latest"));
            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        _store.RegisterIndexes<ContentItemIndexProvider>();
        _store.RegisterIndexes<ContainedPartIndexProvider>();
        _store.RegisterIndexes<TermsIndexProvider>();

        await using (var session = _store.CreateSession())
        {
            var modified = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            for (var i = 0; i < s_items.Length; i++)
            {
                var contentItem = new ContentItem
                {
                    ContentItemId = s_items[i].Name,
                    ContentItemVersionId = s_items[i].Name,
                    ContentType = "Article",
                    DisplayText = s_items[i].Name,
                    Latest = true,
                    Published = true,
                    ModifiedUtc = modified.AddDays(-i),
                };

                if (i % 2 == 0)
                {
                    contentItem.Weld(new ContainedPart { ListContentItemId = ListId, ListContentType = "Blog", Order = i });
                }

                await session.SaveAsync(contentItem, cancellationToken: TestContext.Current.CancellationToken);
            }

            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }
    }

    public ValueTask DisposeAsync()
    {
        _store?.Dispose();
        _store = null;

        if (_tempFilename != null && File.Exists(_tempFilename))
        {
            try
            {
                File.Delete(_tempFilename);
            }
            catch
            {
            }
        }

        return ValueTask.CompletedTask;
    }

    [Theory]
    [InlineData("")]
    [InlineData("sort:Modified")]
    [InlineData("status:Latest")]
    [InlineData("status:Published sort:Modified")]
    [InlineData("type:Article")]
    [InlineData("sort:Title")]
    [InlineData("sort:Created")]
    [InlineData("sort:Published")]
    public async Task QueryAsync_ContentItemIndexOnly_IsNotGrouped(string filter)
    {
        var result = await ListAsync(filter);

        Assert.False(result.Grouped);
        Assert.Equal(5, result.Count);
        Assert.Equal(["A", "B", "C", "D", "E"], result.Items);
    }

    [Fact]
    public async Task CountAsync_ContentItemIndexOnly_ReadsTheIndexTable()
    {
        var result = await ListAsync(string.Empty);

        Assert.Equal(5, result.Count);
        Assert.Contains("count(*)", result.CountQuery, StringComparison.Ordinal);
        Assert.DoesNotContain("[Document]", result.CountQuery, StringComparison.Ordinal);
    }

    [Fact]
    public async Task QueryAsync_SameModifiedDate_OrdersTheLastSavedFirst()
    {
        await using (var session = _store.CreateSession())
        {
            var modified = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            foreach (var name in new[] { "X", "Y", "Z" })
            {
                await session.SaveAsync(new ContentItem
                {
                    ContentItemId = name,
                    ContentItemVersionId = name,
                    ContentType = "Article",
                    Latest = true,
                    ModifiedUtc = modified,
                }, cancellationToken: TestContext.Current.CancellationToken);
            }

            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var result = await ListAsync(string.Empty);

        Assert.False(result.Grouped);
        Assert.Equal(["Z", "Y", "X", "A", "B", "C", "D", "E"], result.Items);
    }

    [Fact]
    public async Task QueryAsync_Search_IsGrouped()
    {
        var result = await ListAsync("C");

        Assert.True(result.Grouped);
        Assert.Equal(1, result.Count);
        Assert.Equal(["C"], result.Items);
        Assert.Contains("[Document]", result.CountQuery, StringComparison.Ordinal);
    }

    [Fact]
    public async Task QueryAsync_FilterJoiningSingleRecordIndex_IsNotGrouped()
    {
        var result = await ListAsync(string.Empty, filters: [new ListFilter()]);

        Assert.False(result.Grouped);
        Assert.Equal(3, result.Count);
        Assert.Equal(["A", "C", "E"], result.Items);
        Assert.DoesNotContain("[Document]", result.CountQuery, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Taxonomy:" + TaxonomyId, new[] { "A", "B", "C", "D" })]
    [InlineData("Term:t1", new[] { "A", "B", "C" })]
    [InlineData("Term:t3", new[] { "C" })]
    public async Task QueryAsync_TaxonomyFilter_ReturnsEachItemOnce(string selected, string[] expected)
    {
        var result = await ListAsync(string.Empty, selectedTaxonomy: selected);

        Assert.Equal(expected.Length, result.Count);
        Assert.Equal(expected, result.Items);
        Assert.True(result.Grouped);
    }

    [Fact]
    public async Task QueryAsync_TaxonomyFilterWithoutSelection_IsNotGrouped()
    {
        var result = await ListAsync(string.Empty, selectedTaxonomy: string.Empty);

        Assert.False(result.Grouped);
        Assert.Equal(["A", "B", "C", "D", "E"], result.Items);
    }

    [Fact]
    public async Task QueryAsync_FilterJoiningMultiRecordIndex_ReturnsEachItemOnce()
    {
        var result = await ListAsync(string.Empty, filters: [new TaxonomyFilter()]);

        Assert.Equal(4, result.Count);
        Assert.Equal(["A", "B", "C", "D"], result.Items);
        Assert.True(result.Grouped);
    }

    [Theory]
    [InlineData("")]
    [InlineData("sort:Title")]
    [InlineData("sort:Published")]
    [InlineData("status:Published")]
    [InlineData("type:Article C")]
    [InlineData("A OR C")]
    [InlineData("A AND C")]
    public async Task QueryGroupedAsync_FilteredSource_MatchesDocumentsWithoutLoadingThem(string filter)
    {
        using var services = CreateServices();
        await using var session = _store.CreateSession();
        var builder = new QueryEngineBuilder<ContentItem>();
        new DefaultContentsAdminListFilterProvider().Build(builder);
        var parser = builder.Build();
        var service = new DefaultContentsAdminListQueryService(
            session, services, [new TaxonomyFilter()],
            Options.Create(new ContentsAdminListFilterOptions()),
            NullLogger<DefaultContentsAdminListQueryService>.Instance);
        var updater = Mock.Of<IUpdateModel>();
        var result = await service.QueryGroupedAsync(
            new ContentOptionsViewModel { FilterResult = parser.Parse(filter) }, updater, new TestGroupingProvider(), 0, 10,
            cancellationToken: TestContext.Current.CancellationToken);
        var indexes = result.Groups.SelectMany(group => group.Source.Cast<ContentItemIndex>()).ToArray();
        var projectionSql = _logger.Query;
        var documents = await (await service.QueryAsync(
            new ContentOptionsViewModel { FilterResult = parser.Parse(filter) }, updater)).ListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(documents.Select(item => item.ContentItemVersionId), indexes.Select(index => index.ContentItemVersionId));
        Assert.Equal(indexes.Length, indexes.Select(index => index.DocumentId).Distinct().Count());
        Assert.Equal(documents.Count, result.TotalCount);
        if (indexes.Length > 0)
        {
            Assert.DoesNotContain("[Content]", projectionSql, StringComparison.Ordinal);
            Assert.Contains("WHERE p.oc_row > @oc_skip AND p.oc_row <= @oc_end", projectionSql, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task QueryGroupedAsync_DuplicateJoins_PagesDistinctRowsInTheDatabase()
    {
        using var services = CreateServices();
        await using var session = _store.CreateSession();
        var builder = new QueryEngineBuilder<ContentItem>();
        new DefaultContentsAdminListFilterProvider().Build(builder);
        var service = new DefaultContentsAdminListQueryService(
            session, services, [new TaxonomyFilter()],
            Options.Create(new ContentsAdminListFilterOptions()),
            NullLogger<DefaultContentsAdminListQueryService>.Instance);
        var seen = new List<string>();
        foreach (var skip in new[] { 0, 2, 4 })
        {
            var result = await service.QueryGroupedAsync(
                new ContentOptionsViewModel { FilterResult = builder.Build().Parse("sort:Title") },
                Mock.Of<IUpdateModel>(), new TestGroupingProvider(), skip, 2,
                cancellationToken: TestContext.Current.CancellationToken);
            Assert.Equal(4, result.TotalCount);
            var rows = result.Groups.SelectMany(group => group.Source.Cast<ContentItemIndex>()).ToArray();
            Assert.Equal(skip < 4 ? 2 : 0, rows.Length);
            Assert.All(result.Groups, group => Assert.Equal(4, group.TotalCount));
            seen.AddRange(rows.Select(row => row.DisplayText));
        }

        Assert.Equal(["A", "B", "C", "D"], seen);
    }

    [Fact]
    public async Task QueryGroupedAsync_FilterReplacingQuery_RejectsUnsupportedProjection()
    {
        using var services = CreateServices();
        await using var session = _store.CreateSession();
        var builder = new QueryEngineBuilder<ContentItem>();
        new DefaultContentsAdminListFilterProvider().Build(builder);
        builder.WithNamedTerm("replacement", term => term
            .OneCondition((value, query) => session.Query<ContentItem>().With<ContentItemIndex>(index => index.DisplayText == value)));
        var service = new DefaultContentsAdminListQueryService(
            session, services, [],
            Options.Create(new ContentsAdminListFilterOptions()),
            NullLogger<DefaultContentsAdminListQueryService>.Instance);

        await Assert.ThrowsAsync<NotSupportedException>(() => service.QueryGroupedAsync(
            new ContentOptionsViewModel { FilterResult = builder.Build().Parse("replacement:A") },
            Mock.Of<IUpdateModel>(), new TestGroupingProvider(), 0, 10, cancellationToken: TestContext.Current.CancellationToken));
    }

    private sealed class TestGroupingProvider : IContentsAdminListGroupingProvider
    {
        public string Name => "ContentType";
        public LocalizedString DisplayName => new("Content type", "Content type");
        public string GetKeySql(ContentsAdminListGroupingContext context) => context.ContentColumn(nameof(ContentItemIndex.ContentType));
        public ValueTask<string> GetTitleAsync(string key, string firstDisplayText, CancellationToken cancellationToken = default)
            => ValueTask.FromResult(key);
    }

    [Fact]
    public async Task QueryAsync_CustomTerm_ReturnsEachItemOnce()
    {
        var result = await ListAsync("term:t1", configure: builder => builder
            .WithNamedTerm("term", term => term
                .OneCondition((val, query) => query.With<TaxonomyIndex>(x => x.TermContentItemId == val))));

        Assert.Equal(["A", "B", "C"], result.Items);
        Assert.True(result.Grouped);
    }

    [Fact]
    public async Task QueryAsync_CustomAlwaysRunTerm_ReturnsEachItemOnce()
    {
        var result = await ListAsync(string.Empty, configure: builder => builder
            .WithNamedTerm("term", term => term
                .OneCondition((val, query) => query.With<TaxonomyIndex>(x => x.TaxonomyContentItemId == TaxonomyId))
                .AlwaysRun()));

        Assert.Equal(["A", "B", "C", "D"], result.Items);
        Assert.True(result.Grouped);
    }

    private async Task<ListResult> ListAsync(
        string filter,
        string selectedTaxonomy = null,
        IContentsAdminListFilter[] filters = null,
        Action<QueryEngineBuilder<ContentItem>> configure = null)
    {
        var builder = new QueryEngineBuilder<ContentItem>();
        new DefaultContentsAdminListFilterProvider().Build(builder);
        configure?.Invoke(builder);
        var parser = builder.Build();

        var updater = new Mock<IUpdateModel>();
        updater
            .Setup(value => value.TryUpdateModelAsync(It.IsAny<TaxonomyContentsAdminFilterViewModel>(), "Taxonomy" + TaxonomyId))
            .Callback((TaxonomyContentsAdminFilterViewModel viewModel, string _) => viewModel.SelectedContentItemId = selectedTaxonomy)
            .ReturnsAsync(true);

        var site = new SiteSettings();
        site.Put(new TaxonomyContentsAdminListSettings { TaxonomyContentItemIds = [TaxonomyId] });

        var siteService = new Mock<ISiteService>();
        siteService.Setup(service => service.GetSiteSettingsAsync()).ReturnsAsync(site);

        using var services = CreateServices();

        // A query can only run once, the controller runs one for the count, and one for the page.
        async Task<IQuery<ContentItem>> QueryAsync(YesSql.ISession session)
        {
            List<IContentsAdminListFilter> listFilters = [.. filters ?? []];
            if (selectedTaxonomy != null)
            {
                listFilters.Add(new TaxonomyContentsAdminListFilter(siteService.Object));
            }

            var queryService = new DefaultContentsAdminListQueryService(
                session,
                services,
                listFilters,
                Options.Create(new ContentsAdminListFilterOptions()),
                NullLogger<DefaultContentsAdminListQueryService>.Instance);

            return await queryService.QueryAsync(new ContentOptionsViewModel { FilterResult = parser.Parse(filter) }, updater.Object);
        }

        int count;
        await using (var session = _store.CreateSession())
        {
            count = await (await QueryAsync(session)).CountAsync(TestContext.Current.CancellationToken);
        }

        var countQuery = _logger.Query;

        // Two items at a time, as a duplicate would also move the items after it to another page.
        var items = new List<string>();
        for (var page = 0; ; page++)
        {
            await using var session = _store.CreateSession();
            var query = await QueryAsync(session);
            var pageOfItems = await query.Skip(page * 2).Take(2).ListAsync(TestContext.Current.CancellationToken);

            if (pageOfItems.Count == 0)
            {
                return new ListResult(count, items, _logger.Query.Contains("GROUP BY", StringComparison.Ordinal), countQuery);
            }

            items.AddRange(pageOfItems.Select(item => item.ContentItemId));
        }
    }

    private static ServiceProvider CreateServices()
    {
        var authorizationService = new Mock<IAuthorizationService>();
        authorizationService
            .Setup(service => service.AuthorizeAsync(
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<object>(),
                It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .ReturnsAsync(AuthorizationResult.Success());

        var article = new ContentTypeDefinitionBuilder()
            .WithName("Article")
            .WithDisplayName("Article")
            .Listable()
            .Build();

        var definitionManager = new Mock<IContentDefinitionManager>();
        definitionManager.Setup(manager => manager.ListTypeDefinitionsAsync()).ReturnsAsync(new[] { article }.AsEnumerable());
        definitionManager.Setup(manager => manager.GetTypeDefinitionAsync("Article")).ReturnsAsync(article);

        return new ServiceCollection()
            .AddSingleton<IHttpContextAccessor>(new HttpContextAccessor
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "user")], "Test")),
                },
            })
            .AddSingleton(authorizationService.Object)
            .AddSingleton(definitionManager.Object)
            .BuildServiceProvider();
    }

    private sealed record ListResult(int Count, List<string> Items, bool Grouped, string CountQuery);

    // A module's filter joining an index with several records per document.
    private sealed class TaxonomyFilter : IContentsAdminListFilter
    {
        public Task FilterAsync(ContentOptionsViewModel model, IQuery<ContentItem> query, IUpdateModel updater)
        {
            query.With<TaxonomyIndex>(x => x.TaxonomyContentItemId == TaxonomyId);

            return Task.CompletedTask;
        }
    }

    // A module's filter joining an index with a single record per document.
    private sealed class ListFilter : IContentsAdminListFilter
    {
        public Task FilterAsync(ContentOptionsViewModel model, IQuery<ContentItem> query, IUpdateModel updater)
        {
            query.With<ContainedPartIndex>(x => x.ListContentItemId == ListId);

            return Task.CompletedTask;
        }
    }

    private sealed class TermsIndexProvider : IndexProvider<ContentItem>
    {
        public override void Describe(DescribeContext<ContentItem> context)
            => context.For<TaxonomyIndex>()
                .Map(contentItem => s_items
                    .Where(item => item.Name == contentItem.ContentItemId)
                    .SelectMany(item => item.Terms)
                    .Select(term => new TaxonomyIndex
                    {
                        TaxonomyContentItemId = TaxonomyId,
                        ContentItemId = contentItem.ContentItemId,
                        ContentType = contentItem.ContentType,
                        ContentPart = "Part",
                        ContentField = "Field",
                        TermContentItemId = term,
                        Published = contentItem.Published,
                        Latest = contentItem.Latest,
                    }));
    }

    private sealed class QueryLogger : ILogger
    {
        public string Query { get; private set; } = string.Empty;

        public IDisposable BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Debug;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
            => Query = formatter(state, exception);
    }
}
