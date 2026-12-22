using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.Lists.Models;
using OrchardCore.Lists.Services;
using OrchardCore.Navigation;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.Modules.OrchardCore.Lists;

public class ContainerServiceTests
{
    private const string ListId = "magazine";

    [Fact]
    public async Task QueryContainedItemsAsync_SeveralListParts_ReturnsTheItemsOfTheListPart()
    {
        using var context = await CreateContextAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var containerService = scope.ServiceProvider.GetRequiredService<IContainerService>();

            // The items that don't specify a list part belong to the default one.
            await AssertItemsAsync(containerService, new() { ListPartName = nameof(ListPart), IsDefaultListPart = true }, ["Default 1", "Default 2", "Unassigned"]);
            await AssertItemsAsync(containerService, new() { ListPartName = "Articles" }, ["Article 1", "Article 2"]);
            await AssertItemsAsync(containerService, new() { ListPartName = "News" }, []);
            await AssertItemsAsync(containerService, new(), ["Article 1", "Article 2", "Default 1", "Default 2", "Unassigned"]);
        });
    }

    [Fact]
    public async Task SetInitialOrder_ListPart_KeepsTheOrderOfTheOtherListParts()
    {
        using var context = await CreateContextAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var definitionManager = scope.ServiceProvider.GetRequiredService<IContentDefinitionManager>();
            var definition = await definitionManager.GetTypeDefinitionAsync("Magazine");
            var listPart = definition.Parts.Single(part => part.Name == "Articles");

            await scope.ServiceProvider.GetRequiredService<IContainerService>().SetInitialOrder("Magazine", listPart);
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var containerService = scope.ServiceProvider.GetRequiredService<IContainerService>();
            var items = await containerService.QueryContainedItemsAsync(ListId, true, new Pager(1, 10, 10), new ContainedItemOptions());
            var orders = items.ToDictionary(item => item.DisplayText, item => item.TryGet<ContainedPart>(out var part) ? part.Order : -1);

            Assert.Equal([0, 1], new[] { orders["Article 1"], orders["Article 2"] }.Order());
            Assert.Equal(10, orders["Default 1"]);
            Assert.Equal(11, orders["Default 2"]);
            Assert.Equal(12, orders["Unassigned"]);
        });
    }

    private static async Task AssertItemsAsync(IContainerService containerService, ContainedItemOptions options, string[] expected)
    {
        foreach (var enableOrdering in new[] { true, false })
        {
            var items = await containerService.QueryContainedItemsAsync(ListId, enableOrdering, new Pager(1, 10, 10), options);
            Assert.Equal(expected, items.Select(item => item.DisplayText).Order());

            items = await containerService.QueryContainedItemsAsync(ListId, enableOrdering, new PagerSlim(null, null, 10), options);
            Assert.Equal(expected, items.Select(item => item.DisplayText).Order());
        }

        Assert.Equal(expected.Length, await containerService.GetItemCountAsync(ListId, options));
    }

    private static async Task<SiteContext> CreateContextAsync()
    {
        var context = new SiteContext();
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var definitionManager = scope.ServiceProvider.GetRequiredService<IContentDefinitionManager>();
            await definitionManager.AlterPartDefinitionAsync(nameof(ListPart), part => part.Attachable().Reusable());
            await definitionManager.AlterTypeDefinitionAsync("Magazine", type => type
                .WithPart(nameof(ListPart))
                .WithPart("Articles", nameof(ListPart), _ => { })
                .WithPart("News", nameof(ListPart), _ => { }));

            var contentManager = scope.ServiceProvider.GetRequiredService<IContentManager>();
            await contentManager.CreateAsync(new ContentItem { ContentType = "Magazine", ContentItemId = ListId, DisplayText = "Magazine" });

            var order = 10;
            foreach (var (name, listPartName) in new[]
            {
                ("Default 1", nameof(ListPart)),
                ("Default 2", nameof(ListPart)),
                ("Unassigned", null),
                ("Article 1", "Articles"),
                ("Article 2", "Articles"),
            })
            {
                var contentItem = await contentManager.NewAsync("BlogPost");
                contentItem.DisplayText = name;
                contentItem.Alter<ContainedPart>(part =>
                {
                    part.ListContentItemId = ListId;
                    part.ListContentType = "Magazine";
                    part.ListPartName = listPartName;
                    part.Order = order++;
                });

                await contentManager.CreateAsync(contentItem);
            }
        });

        return context;
    }
}
