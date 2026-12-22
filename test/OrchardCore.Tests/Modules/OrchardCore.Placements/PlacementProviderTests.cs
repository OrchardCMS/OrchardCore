using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Descriptors.ShapePlacementStrategy;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Placements.Models;
using OrchardCore.Placements.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.Placements;

public class PlacementProviderTests
{
    [Fact]
    public async Task ResolvePlacement_StoredRuleWithATabAndACard_MarksThemAsDataOwned()
    {
        var placement = await ResolveAsync(new PlacementNode { Location = "Parts:1#Settings;2%Details" });

        Assert.Equal("Settings", placement.Tab.Name);
        Assert.Equal("2", placement.Tab.Position);
        Assert.True(placement.Tab.IsDataOwned);
        Assert.Equal("Details", placement.Card.Name);
        Assert.True(placement.Card.IsDataOwned);
    }

    [Fact]
    public async Task ResolvePlacement_StoredRuleWithoutALocation_KeepsNoTab()
    {
        var placement = await ResolveAsync(new PlacementNode { Alternates = ["TextField__Custom"] });

        Assert.False(placement.Tab.HasValue);
        Assert.False(placement.Tab.IsDataOwned);
    }

    private static async Task<PlacementInfo> ResolveAsync(PlacementNode node)
    {
        var document = new PlacementsDocument();
        document.Placements["TextField"] = [node];

        var store = new Mock<IPlacementStore>();
        store.Setup(placementStore => placementStore.GetPlacementsAsync()).ReturnsAsync(document);

        var provider = new PlacementProvider(new PlacementsManager(store.Object, [], Mock.Of<IStringLocalizer<PlacementsManager>>()), []);
        var resolver = await provider.BuildPlacementInfoResolverAsync(Mock.Of<IBuildShapeContext>());

        return resolver.ResolvePlacement(new ShapePlacementContext("TextField", "Edit", differentiator: string.Empty, zoneShape: null));
    }
}
