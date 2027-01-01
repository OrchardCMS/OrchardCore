using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.Lists.Indexes;
using OrchardCore.Lists.Models;
using YesSql;
using YesSql.Sql;
using ISession = YesSql.ISession;
using ListsMigrations = OrchardCore.Lists.Migrations;

namespace OrchardCore.Tests.Modules.OrchardCore.Lists;

public class ListsMigrationsTests
{
    [Fact]
    public async Task UpdateFrom4Async_ExistingItems_AssignsTheItemsOfNamedListParts()
    {
        using var context = new SeveralListsContext();
        await context.InitializeAsync();

        // The lists and their items as a tenant at version 4 has them.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var contentManager = scope.ServiceProvider.GetRequiredService<IContentManager>();
            await SeveralListsContext.CreateItemAsync(contentManager, "Article", "Article", null);
            await SeveralListsContext.CreateItemAsync(contentManager, "Page", "Page", null);
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var definitionManager = scope.ServiceProvider.GetRequiredService<IContentDefinitionManager>();
            await definitionManager.AlterPartDefinitionAsync(nameof(ListPart), part => part.Reusable(false));

            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            foreach (var contentItem in await session.Query<ContentItem, ContainedPartIndex>().ListAsync(TestContext.Current.CancellationToken))
            {
                contentItem.Alter<ContainedPart>(part => part.ListPartName = null);
                await session.SaveAsync(contentItem);
            }
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var session = scope.ServiceProvider.GetRequiredService<ISession>();
            var migrations = new ListsMigrations(scope.ServiceProvider.GetRequiredService<IContentDefinitionManager>())
            {
                SchemaBuilder = new SchemaBuilder(session.Store.Configuration, await session.BeginTransactionAsync(TestContext.Current.CancellationToken)),
            };

            await migrations.SchemaBuilder.AlterIndexTableAsync<ContainedPartIndex>(table => table.DropColumn("ListPartName"));

            Assert.Equal(5, await migrations.UpdateFrom4Async());
        });

        await context.WaitForDeferredTasksAsync(TestContext.Current.CancellationToken);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var definitionManager = scope.ServiceProvider.GetRequiredService<IContentDefinitionManager>();
            Assert.True((await definitionManager.GetPartDefinitionAsync(nameof(ListPart))).IsReusable());

            var session = scope.ServiceProvider.GetRequiredService<ISession>();
            var indexes = await session.QueryIndex<ContainedPartIndex>().ListAsync(TestContext.Current.CancellationToken);
            var names = indexes.Where(index => index.ListContentItemId == SeveralListsContext.ListId).ToDictionary(index => index.DisplayText, index => index.ListPartName);

            Assert.Equal("Articles", names["Article"]);
            Assert.Equal("News", names["Page"]);

            // No name stands for the list part named 'ListPart', the only one of the content types that didn't use named parts.
            Assert.Null(names["Default 1"]);
            Assert.All(indexes.Where(index => index.ListContentType == "Blog"), index => Assert.Null(index.ListPartName));
        });
    }
}
