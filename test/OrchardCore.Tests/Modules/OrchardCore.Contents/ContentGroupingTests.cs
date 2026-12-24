using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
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
using OrchardCore.Data.Migration;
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
        Assert.Equal(5, await new LocalizationMigrations(Mock.Of<IContentDefinitionManager>(), _store) { SchemaBuilder = schema }.CreateAsync());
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
    public async Task OrderByGroup_LocalizationSets_KeepsGroupsContiguousAcrossPages()
    {
        await SaveAsync(("german", "b-set", "de"), ("plain", null, null), ("french", "a-set", "fr"), ("other-plain", null, null), ("english", "a-set", "en"));

        await using var reader = _store.CreateSession();
        using var services = CreateServices(reader);
        var provider = GetProvider(services);
        var rows = new List<string>();
        for (var skip = 0; skip < 6; skip += 2)
        {
            var page = await provider.OrderByGroup(reader.Query<ContentItem>())
                .ThenByContentsOrder(ContentsOrder.Title)
                .Skip(skip)
                .Take(2)
                .ListAsync(TestContext.Current.CancellationToken);
            rows.AddRange(page.Select(item => item.DisplayText));
        }

        // Items that aren't localized have no set, and come last.
        Assert.Equal(["english", "french", "german", "other-plain", "plain"], rows);
    }

    [Fact]
    public async Task GroupAsync_LocalizationSets_GroupsTranslationsAndOtherItemsTogether()
    {
        await SaveAsync(("english", "shared", "en"), ("french", "shared", "fr"), ("plain", null, null), ("other-plain", null, null));

        await using var reader = _store.CreateSession();
        using var services = CreateServices(reader);
        var provider = GetProvider(services);
        var items = await provider.OrderByGroup(reader.Query<ContentItem>())
            .ThenByContentsOrder(ContentsOrder.Title)
            .ListAsync(TestContext.Current.CancellationToken);
        var groups = await provider.GroupAsync(items, TestContext.Current.CancellationToken);

        Assert.Equal(["english", "Not localized"], groups.Select(group => group.Title));
        Assert.Equal([2, 2], groups.Select(group => group.Source.Cast<ContentItem>().Count()));
        Assert.Equal(2, groups.Select(group => group.Key).Distinct(StringComparer.Ordinal).Count());
    }

    [Theory]
    [InlineData("culture:FR", "french")]
    [InlineData("culture:en", "english")]
    public async Task OrderByGroup_CultureFilter_KeepsExcludedTranslationsOut(string filter, string expected)
    {
        await SaveAsync(("english", "shared", "en"), ("french", "shared", "fr"));

        await using var reader = _store.CreateSession();
        using var services = CreateServices(reader);
        var builder = new QueryEngineBuilder<ContentItem>();
        new LocalizationPartContentsAdminListFilterProvider().Build(builder);
        var queryService = new DefaultContentsAdminListQueryService(reader, services, [],
            Options.Create(new ContentsAdminListFilterOptions()), NullLogger<DefaultContentsAdminListQueryService>.Instance);
        var query = await queryService.QueryAsync(
            new ContentOptionsViewModel { FilterResult = builder.Build().Parse(filter) }, Mock.Of<IUpdateModel>());
        var items = await GetProvider(services).OrderByGroup(query)
            .ThenByContentsOrder(ContentsOrder.Title)
            .ListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(expected, Assert.Single(items).DisplayText);
    }

    [Fact]
    public async Task OrderByGroup_TextSearch_ListsItemsThatAreNotLocalizedLast()
    {
        await SaveAsync(("plain", null, null), ("english", "shared", "en"), ("french", "shared", "fr"));

        await using var reader = _store.CreateSession();
        using var services = CreateServices(reader);

        // A condition with alternatives makes YesSql group the rows by document, and aggregate the order columns.
        var query = reader.Query<ContentItem>().Any(
            item => item.With<ContentItemIndex>(index => index.DisplayText.Contains("l")),
            item => item.With<ContentItemIndex>(index => index.ContentType == "Article"));
        var items = await GetProvider(services).OrderByGroup(query)
            .ThenByContentsOrder(ContentsOrder.Title)
            .ListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["english", "french", "plain"], items.Select(item => item.DisplayText));
    }

    [Fact]
    public async Task UpdateFrom4_ExistingItems_IndexesEveryVersion()
    {
        await SaveAsync(("english", "shared", "en"), ("plain", null, null));
        await SaveOldVersionAsync("english", "shared", "en");

        await using (var session = _store.CreateSession())
        {
            var schema = new SchemaBuilder(_store.Configuration, await session.BeginTransactionAsync(TestContext.Current.CancellationToken));
            await schema.DropTableAsync(nameof(LocalizationSetIndex));
            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using (var session = _store.CreateSession())
        {
            var schema = new SchemaBuilder(_store.Configuration, await session.BeginTransactionAsync(TestContext.Current.CancellationToken));
            Assert.Equal(5, await new LocalizationMigrations(Mock.Of<IContentDefinitionManager>(), _store) { SchemaBuilder = schema }.UpdateFrom4Async());
            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        Assert.Equal(["shared", null, "shared"], await GetLocalizationSetsAsync());
    }

    [Fact]
    public async Task FeatureEventHandler_FeatureEnabledAgain_IndexesItemsWithoutRecord()
    {
        await SaveAsync(("english", "shared", "en"), ("plain", null, null), ("other-plain", null, null));

        await using (var session = _store.CreateSession())
        {
            // An item saved while the feature was disabled has no record.
            var transaction = await session.BeginTransactionAsync(TestContext.Current.CancellationToken);
            await using var command = transaction.Connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "DELETE FROM grouping_LocalizationSetIndex WHERE DocumentId = (SELECT DocumentId FROM grouping_ContentItemIndex WHERE ContentItemId = 'plain')";
            Assert.Equal(1, await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken));
            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using (var session = _store.CreateSession())
        {
            var migrationManager = new Mock<IDataMigrationManager>();
            migrationManager.Setup(manager => manager.GetFeaturesThatNeedUpdateAsync()).ReturnsAsync([]);
            using var services = new ServiceCollection().AddSingleton(migrationManager.Object).AddSingleton(session).BuildServiceProvider();
            var feature = Mock.Of<global::OrchardCore.Environment.Extensions.Features.IFeatureInfo>(info => info.Id == "OrchardCore.ContentLocalization");
            await new global::OrchardCore.ContentLocalization.Handlers.LocalizationSetIndexFeatureEventHandler(services).EnabledAsync(feature);
            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        Assert.Equal(["shared", null, null], await GetLocalizationSetsAsync());
    }

    [Fact]
    public async Task FeatureEventHandler_FeatureInstalled_LeavesIndexingToMigration()
    {
        var feature = Mock.Of<global::OrchardCore.Environment.Extensions.Features.IFeatureInfo>(info => info.Id == "OrchardCore.ContentLocalization");
        using var services = new ServiceCollection().BuildServiceProvider();
        var handler = new global::OrchardCore.ContentLocalization.Handlers.LocalizationSetIndexFeatureEventHandler(services);

        await handler.InstalledAsync(feature);

        // Indexing would resolve the session, which isn't registered here.
        await handler.EnabledAsync(feature);
    }

    [Fact]
    public async Task FeatureEventHandler_MigrationPending_LeavesIndexingToMigration()
    {
        var feature = Mock.Of<global::OrchardCore.Environment.Extensions.Features.IFeatureInfo>(info => info.Id == "OrchardCore.ContentLocalization");
        var migrationManager = new Mock<IDataMigrationManager>();
        migrationManager
            .Setup(manager => manager.GetFeaturesThatNeedUpdateAsync())
            .Returns(Task.FromResult<IEnumerable<string>>(["OrchardCore.ContentLocalization"]));
        using var services = new ServiceCollection().AddSingleton(migrationManager.Object).BuildServiceProvider();
        var handler = new global::OrchardCore.ContentLocalization.Handlers.LocalizationSetIndexFeatureEventHandler(services);

        // The feature is enabled again after an upgrade, so it isn't installed. Indexing would resolve the session, which
        // isn't registered here.
        await handler.EnabledAsync(feature);

        migrationManager.Verify(manager => manager.GetFeaturesThatNeedUpdateAsync(), Times.Once());
    }

    private async Task SaveAsync(params (string Name, string Set, string Culture)[] items)
    {
        await using var session = _store.CreateSession();
        foreach (var (name, set, culture) in items)
        {
            var item = new ContentItem { ContentItemId = name, ContentItemVersionId = name, ContentType = "Article", DisplayText = name, Latest = true };
            if (set != null)
            {
                item.Weld(new LocalizationPart { LocalizationSet = set, Culture = culture });
            }

            await session.SaveAsync(item, cancellationToken: TestContext.Current.CancellationToken);
        }

        await session.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    // Only the latest and the published versions are in the localized index.
    private async Task SaveOldVersionAsync(string name, string set, string culture)
    {
        await using var session = _store.CreateSession();
        var item = new ContentItem { ContentItemId = name, ContentItemVersionId = "old", ContentType = "Article", DisplayText = name };
        item.Weld(new LocalizationPart { LocalizationSet = set, Culture = culture });
        await session.SaveAsync(item, cancellationToken: TestContext.Current.CancellationToken);
        await session.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<IEnumerable<string>> GetLocalizationSetsAsync()
    {
        await using var session = _store.CreateSession();
        var records = await session.QueryIndex<LocalizationSetIndex>().ListAsync(TestContext.Current.CancellationToken);

        return records.OrderBy(record => record.DocumentId).Select(record => record.LocalizationSet).ToArray();
    }

    private static IContentsAdminListGroupingProvider GetProvider(IServiceProvider services)
        => Assert.IsAssignableFrom<IContentsAdminListGroupingProvider>(
            Assert.Single(services.GetKeyedServices<IAdminListGroupingProvider>(new AdminListGroupingProviderKey("Contents"))));

    private static ServiceProvider CreateServices(YesSql.ISession session)
    {
        var services = new ServiceCollection().AddLogging().AddLocalization().AddSingleton(session).AddSingleton(session.Store);
        new global::OrchardCore.ContentLocalization.Startup().ConfigureServices(services);
        return services.BuildServiceProvider();
    }
}
