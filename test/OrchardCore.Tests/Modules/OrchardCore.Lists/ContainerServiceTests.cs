using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.Lists.Models;
using OrchardCore.Lists.Services;
using OrchardCore.Navigation;

namespace OrchardCore.Tests.Modules.OrchardCore.Lists;

public class ContainerServiceTests
{
    [Fact]
    public async Task QueryContainedItemsAsync_SeveralListParts_ReturnsTheItemsOfTheListPart()
    {
        using var context = new SeveralListsContext();
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var containerService = scope.ServiceProvider.GetRequiredService<IContainerService>();

            // The items that don't specify a list part belong to the one named 'ListPart'.
            await AssertItemsAsync(containerService, new() { ListPartName = nameof(ListPart) }, ["Default 1", "Default 2", "Unassigned"]);
            await AssertItemsAsync(containerService, new() { ListPartName = "Articles" }, ["Article 1", "Article 2"]);
            await AssertItemsAsync(containerService, new() { ListPartName = "News" }, []);
            await AssertItemsAsync(containerService, new(), ["Article 1", "Article 2", "Default 1", "Default 2", "Unassigned"]);
        });
    }

    [Fact]
    public async Task SetInitialOrder_ListPart_KeepsTheOrderOfTheOtherListParts()
    {
        using var context = new SeveralListsContext();
        await context.InitializeAsync();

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
            var items = await containerService.QueryContainedItemsAsync(SeveralListsContext.ListId, true, new Pager(1, 10, 10), new ContainedItemOptions());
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
            var items = await containerService.QueryContainedItemsAsync(SeveralListsContext.ListId, enableOrdering, new Pager(1, 10, 10), options);
            Assert.Equal(expected, items.Select(item => item.DisplayText).Order());

            items = await containerService.QueryContainedItemsAsync(SeveralListsContext.ListId, enableOrdering, new PagerSlim(null, null, 10), options);
            Assert.Equal(expected, items.Select(item => item.DisplayText).Order());
        }

        Assert.Equal(expected.Length, await containerService.GetItemCountAsync(SeveralListsContext.ListId, options));
    }
}
