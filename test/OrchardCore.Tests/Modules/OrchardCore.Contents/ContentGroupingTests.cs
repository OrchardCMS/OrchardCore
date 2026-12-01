using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Moq;
using OrchardCore.Admin;
using OrchardCore.ContentLocalization.Indexes;
using OrchardCore.ContentLocalization.Models;
using OrchardCore.ContentLocalization.Services;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Contents;
using OrchardCore.Contents.Services;
using OrchardCore.Contents.ViewModels;
using OrchardCore.DisplayManagement.ModelBinding;
using YesSql;
using YesSql.Filters.Query;
using YesSql.Indexes;
using YesSql.Provider.Sqlite;
using YesSql.Sql;
using ContentMigrations = OrchardCore.ContentManagement.Records.Migrations;
using LocalizationMigrations = OrchardCore.ContentLocalization.Records.Migrations;

namespace OrchardCore.Tests.Modules.OrchardCore.Contents;

public sealed class ContentGroupingTests : IAsyncLifetime
{
    private readonly string _filename = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
    private IStore _store;

    public async ValueTask InitializeAsync()
    {
        _store = await StoreFactory.CreateAndInitializeAsync(new Configuration().UseSqLite($"Data Source={_filename};Pooling=False").SetTablePrefix("grouping_"));
        await using var session = _store.CreateSession();
        var schema = new SchemaBuilder(_store.Configuration, await session.BeginTransactionAsync(TestContext.Current.CancellationToken));
        await new ContentMigrations(Mock.Of<IContentDefinitionManager>()) { SchemaBuilder = schema }.CreateAsync();
        Assert.Equal(5, await new LocalizationMigrations(Mock.Of<IContentDefinitionManager>()) { SchemaBuilder = schema }.CreateAsync());
        await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        _store.RegisterIndexes<ContentItemIndexProvider>();
        using var services = CreateServices(session);
        _store.RegisterIndexes(services.GetServices<IIndexProvider>().Append(services.GetRequiredService<LocalizedContentItemIndexProvider>()));
    }

    public ValueTask DisposeAsync()
    {
        _store.Dispose();
        File.Delete(_filename);
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task QueryGroupedAsync_LocalizedVersionsAndPlainItems_PreservesAllRowsAndPageHeaders()
    {
        await using (var session = _store.CreateSession())
        {
            foreach (var (id, set, latest) in new (string, string, bool)[]
            {
                ("english", "shared", true),
                ("plain", null, true),
                ("french", "shared", true),
                ("old-english", "shared", false),
                ("other-plain", null, true),
            })
            {
                var item = new ContentItem { ContentItemId = id, ContentItemVersionId = id, ContentType = "Article", DisplayText = id, Latest = latest };
                if (set != null)
                {
                    item.Weld(new LocalizationPart { LocalizationSet = set, Culture = "en" });
                }

                await session.SaveAsync(item, cancellationToken: TestContext.Current.CancellationToken);
            }

            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var reader = _store.CreateSession();
        using var services = CreateServices(reader);
        var provider = Assert.IsAssignableFrom<IContentsAdminListGroupingProvider>(
            Assert.Single(services.GetKeyedServices<IAdminListGroupingProvider>(new AdminListGroupingProviderKey("Contents"))));
        var builder = new QueryEngineBuilder<ContentItem>();
        builder.WithNamedTerm("all", term => term
            .OneCondition((value, query) => query.With<ContentItemIndex>().OrderBy(index => index.Id)).AlwaysRun());
        var queryService = new DefaultContentsAdminListQueryService(reader, services, [],
            Options.Create(new ContentsAdminListFilterOptions()), NullLogger<DefaultContentsAdminListQueryService>.Instance);
        Task<ContentsAdminListPage> PageAsync(int skip, int take) => queryService.QueryGroupedAsync(
            new ContentOptionsViewModel { FilterResult = builder.Build().Parse(string.Empty) },
            Mock.Of<IUpdateModel>(), provider, skip, take, cancellationToken: TestContext.Current.CancellationToken);
        var groups = (await PageAsync(0, 10)).Groups;

        Assert.Equal([3, 1, 1], groups.Select(group => group.TotalCount));
        Assert.Equal(["english", "french", "old-english", "plain", "other-plain"],
            groups.SelectMany(group => group.Source.Cast<ContentItemIndex>()).Select(index => index.DisplayText));
        var firstPage = (await PageAsync(0, 2)).Groups;
        var secondPage = (await PageAsync(2, 2)).Groups;
        Assert.Equal(firstPage[0].Title, secondPage[0].Title);
        Assert.Equal(3, secondPage[0].TotalCount);
        Assert.Equal(2, secondPage.Sum(group => group.Source.Cast<ContentItemIndex>().Count()));

        builder.WithNamedTerm("filtered", term => term
            .OneCondition((value, query) => query.With<ContentItemIndex>(index => index.Latest && index.DisplayText != "french")));
        var filtered = (await queryService.QueryGroupedAsync(
            new ContentOptionsViewModel { FilterResult = builder.Build().Parse("filtered:true") },
            Mock.Of<IUpdateModel>(), provider, 0, 10, cancellationToken: TestContext.Current.CancellationToken)).Groups;
        Assert.Equal(3, filtered.Sum(group => group.TotalCount));
        Assert.Single(filtered[0].Source.Cast<ContentItemIndex>());
    }

    [Fact]
    public async Task SaveAsync_UnchangedHistoricalDocument_BackfillsMembership()
    {
        long id;
        await using (var session = _store.CreateSession())
        {
            var item = new ContentItem { ContentItemId = "historical", ContentItemVersionId = "historical", ContentType = "Article" };
            item.Weld(new LocalizationPart { LocalizationSet = "shared", Culture = "fr" });
            await session.SaveAsync(item, cancellationToken: TestContext.Current.CancellationToken);
            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
            id = item.Id;
        }

        await using (var session = _store.CreateSession())
        {
            var schema = new SchemaBuilder(_store.Configuration, await session.BeginTransactionAsync(TestContext.Current.CancellationToken));
            await schema.DropTableAsync(nameof(LocalizationSetIndex));
            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using (var session = _store.CreateSession())
        {
            var schema = new SchemaBuilder(_store.Configuration, await session.BeginTransactionAsync(TestContext.Current.CancellationToken));
            Assert.Equal(5, await new LocalizationMigrations(Mock.Of<IContentDefinitionManager>()) { SchemaBuilder = schema }.UpdateFrom4Async());
            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using (var session = _store.CreateSession())
        {
            var item = await session.GetAsync<ContentItem>(id);
            await session.SaveAsync(item, cancellationToken: TestContext.Current.CancellationToken);
            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var reader = _store.CreateSession();
        var membership = Assert.Single(await reader.QueryIndex<LocalizationSetIndex>().ListAsync(TestContext.Current.CancellationToken));
        Assert.Equal(id, membership.DocumentId);
        Assert.Equal("shared", membership.LocalizationSet);
    }

    [Theory]
    [InlineData("culture:FR", "french")]
    [InlineData("culture:en", "english")]
    public async Task QueryGroupedAsync_CultureFilter_DoesNotPullExcludedTranslationsIntoGroups(string filter, string expected)
    {
        await using (var session = _store.CreateSession())
        {
            foreach (var (name, culture) in new[] { ("english", "en"), ("french", "fr") })
            {
                var item = new ContentItem { ContentItemId = name, ContentItemVersionId = name, ContentType = "Article", DisplayText = name, Latest = true };
                item.Weld(new LocalizationPart { LocalizationSet = "shared", Culture = culture });
                await session.SaveAsync(item, cancellationToken: TestContext.Current.CancellationToken);
            }

            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var reader = _store.CreateSession();
        using var services = CreateServices(reader);
        var builder = new QueryEngineBuilder<ContentItem>();
        new LocalizationPartContentsAdminListFilterProvider().Build(builder);
        var queryService = new DefaultContentsAdminListQueryService(reader, services, [],
            Options.Create(new ContentsAdminListFilterOptions()), NullLogger<DefaultContentsAdminListQueryService>.Instance);
        var provider = Assert.IsAssignableFrom<IContentsAdminListGroupingProvider>(
            Assert.Single(services.GetKeyedServices<IAdminListGroupingProvider>(new AdminListGroupingProviderKey("Contents"))));
        var result = await queryService.QueryGroupedAsync(
            new ContentOptionsViewModel { FilterResult = builder.Build().Parse(filter) },
            Mock.Of<IUpdateModel>(), provider, 0, 10, cancellationToken: TestContext.Current.CancellationToken);
        var group = Assert.Single(result.Groups);

        Assert.Equal(expected, Assert.Single(group.Source.Cast<ContentItemIndex>()).DisplayText);
        Assert.Equal(1, group.TotalCount);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task QueryGroupedAsync_LargeResult_ReturnsOnlyThePageAndFullGroupMetadata(bool manyGroups)
    {
        const int count = 10_000;
        for (var start = 0; start < count; start += 200)
        {
            await using var writer = _store.CreateSession();
            for (var i = start; i < start + 200; i++)
            {
                var name = $"item-{i:D5}";
                var item = new ContentItem
                {
                    ContentItemId = name,
                    ContentItemVersionId = name,
                    ContentType = "Article",
                    DisplayText = name,
                    Latest = true,
                };
                item.Weld(new LocalizationPart { LocalizationSet = manyGroups ? $"set-{i / 3}" : "shared", Culture = "en" });
                await writer.SaveAsync(item, cancellationToken: TestContext.Current.CancellationToken);
            }

            await writer.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var reader = _store.CreateSession();
        using var services = CreateServices(reader);
        var provider = Assert.IsAssignableFrom<IContentsAdminListGroupingProvider>(
            Assert.Single(services.GetKeyedServices<IAdminListGroupingProvider>(new AdminListGroupingProviderKey("Contents"))));
        var builder = new QueryEngineBuilder<ContentItem>();
        builder.WithNamedTerm("sort", term => term
            .OneCondition((value, query) => query.With<ContentItemIndex>().OrderBy(index => index.DisplayText)));
        var service = new DefaultContentsAdminListQueryService(reader, services, [],
            Options.Create(new ContentsAdminListFilterOptions()), NullLogger<DefaultContentsAdminListQueryService>.Instance);
        Task<ContentsAdminListPage> PageAsync(int skip, int take, int cap = 0) => service.QueryGroupedAsync(
            new ContentOptionsViewModel { FilterResult = builder.Build().Parse("sort:Title") },
            Mock.Of<IUpdateModel>(), provider, skip, take, cap, TestContext.Current.CancellationToken);

        var page = await PageAsync(9_997, 2);
        Assert.Equal(count, page.TotalCount);
        var group = Assert.Single(page.Groups);
        Assert.Equal(manyGroups ? 3 : count, group.TotalCount);
        Assert.Equal(manyGroups ? "item-09996" : "item-00000", group.Title);
        Assert.Equal(["item-09997", "item-09998"], group.Source.Cast<ContentItemIndex>().Select(item => item.DisplayText));

        var capped = await PageAsync(9_998, 20, 9_999);
        Assert.Equal(9_999, capped.TotalCount);
        Assert.Equal("item-09998", Assert.Single(Assert.Single(capped.Groups).Source.Cast<ContentItemIndex>()).DisplayText);
        var beyond = await PageAsync(count, 20);
        Assert.Equal(count, beyond.TotalCount);
        Assert.Empty(beyond.Groups);
    }

    [Fact]
    public async Task QueryGroupedAsync_CaseInsensitiveKeys_PreservesTheFirstKeyOnContinuationPages()
    {
        await using (var writer = _store.CreateSession())
        {
            foreach (var type in new[] { "Article", "article", "ARTICLE" })
            {
                await writer.SaveAsync(new ContentItem { ContentType = type, DisplayText = type },
                    cancellationToken: TestContext.Current.CancellationToken);
            }

            await writer.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var reader = _store.CreateSession();
        using var services = CreateServices(reader);
        var builder = new QueryEngineBuilder<ContentItem>();
        builder.WithNamedTerm("all", term => term
            .OneCondition((value, query) => query.With<ContentItemIndex>().OrderBy(index => index.Id)).AlwaysRun());
        var service = new DefaultContentsAdminListQueryService(reader, services, [],
            Options.Create(new ContentsAdminListFilterOptions()), NullLogger<DefaultContentsAdminListQueryService>.Instance);
        Task<ContentsAdminListPage> PageAsync(int skip) => service.QueryGroupedAsync(
            new ContentOptionsViewModel { FilterResult = builder.Build().Parse(string.Empty) },
            Mock.Of<IUpdateModel>(), new CaseInsensitiveGroupingProvider(), skip, 2,
            cancellationToken: TestContext.Current.CancellationToken);

        var first = Assert.Single((await PageAsync(0)).Groups);
        var continued = Assert.Single((await PageAsync(2)).Groups);
        Assert.Equal("Article", first.Key);
        Assert.Equal(first.Key, continued.Key);
        Assert.Equal(3, continued.TotalCount);
        Assert.Equal(2, first.Source.Cast<ContentItemIndex>().Count());
        Assert.Single(continued.Source.Cast<ContentItemIndex>());
    }

    private sealed class CaseInsensitiveGroupingProvider : IContentsAdminListGroupingProvider
    {
        public string Name => "CaseInsensitive";
        public LocalizedString DisplayName => new("Case insensitive", "Case insensitive");
        public string GetKeySql(ContentsAdminListGroupingContext context)
            => context.ContentColumn(nameof(ContentItemIndex.ContentType)) + " COLLATE NOCASE";
        public ValueTask<string> GetTitleAsync(string key, string firstDisplayText, CancellationToken cancellationToken = default)
            => ValueTask.FromResult(key);
    }

    private static ServiceProvider CreateServices(YesSql.ISession session)
    {
        var services = new ServiceCollection().AddLogging().AddLocalization().AddSingleton(session);
        new global::OrchardCore.ContentLocalization.Startup().ConfigureServices(services);
        return services.BuildServiceProvider();
    }
}
