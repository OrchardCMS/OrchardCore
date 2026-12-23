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

    [Fact]
    public async Task ResolvePlacement_SeveralRulesThatMatch_CombinesThem()
    {
        var placement = await ResolveAsync(
            new PlacementNode { Location = "Content:1", Alternates = ["A"] },
            new PlacementNode { Location = "Content:9", DisplayType = "Summary" },
            new PlacementNode { Location = "Content:2", Alternates = ["B"], Wrappers = ["C"] },
            new PlacementNode { ShapeType = "Other" });

        Assert.Equal("Content:2", placement.Location);
        Assert.Equal("Other", placement.ShapeType);
        Assert.Equal(["A", "B"], placement.Alternates);
        Assert.Equal(["C"], placement.Wrappers);
        Assert.Equal("OrchardCore.Placements,OrchardCore.Placements,OrchardCore.Placements", placement.Source);
    }

    [Fact]
    public async Task ResolvePlacement_LastRuleHidesTheShape_IsHidden()
    {
        var placement = await ResolveAsync(new PlacementNode { Location = "Content:1" }, new PlacementNode { Location = "-" });

        Assert.True(placement.IsHidden());
    }

    [Fact]
    public async Task ResolvePlacement_NoRuleMatches_ReturnsNull()
    {
        Assert.Null(await ResolveAsync(new PlacementNode { Location = "Content:1", DisplayType = "Summary" }));
        Assert.Null(await ResolveAsync());
    }

    [Fact]
    public async Task ResolvePlacement_InvalidFilterOfAnotherType_IsIgnored()
    {
        // Arrange
        var provider = new Mock<IPlacementNodeFilterProvider>();
        provider.SetupGet(x => x.Key).Returns("custom");
        provider.Setup(x => x.CreateFilter(It.IsAny<object>())).Throws<FormatException>();

        var document = new PlacementsDocument();
        document.Placements["TextField"] = [new PlacementNode { Location = "Content:1" }];
        document.Placements["Invalid"] = [new PlacementNode { Location = "Content:1", Filters = { ["custom"] = "?" } }];

        // Act
        var resolver = await CreateResolverAsync(document, provider.Object);

        // Assert
        Assert.Equal("Content:1", Resolve(resolver, "TextField").Location);
        Assert.Throws<FormatException>(() => Resolve(resolver, "Invalid"));
    }

    [Fact]
    public async Task BuildPlacementInfoResolverAsync_SeveralRequests_CreatesTheRulesOnceForADocument()
    {
        // Arrange
        var provider = new Mock<IPlacementNodeFilterProvider>();
        provider.SetupGet(x => x.Key).Returns("custom");
        provider.Setup(x => x.CreateFilter(It.IsAny<object>())).Returns(_ => true);

        var document = new PlacementsDocument();
        document.Placements["TextField"] = [new PlacementNode { Location = "Content:1", Filters = { ["custom"] = "A" } }];

        var updatedDocument = new PlacementsDocument();
        updatedDocument.Placements["TextField"] = [new PlacementNode { Location = "Content:2", Filters = { ["custom"] = "A" } }];

        // Act
        var first = Resolve(await CreateResolverAsync(document, provider.Object), "TextField");
        var second = Resolve(await CreateResolverAsync(document, provider.Object), "TextField");

        // Assert
        Assert.Same(first, second);
        provider.Verify(x => x.CreateFilter(It.IsAny<object>()), Times.Once);

        var updated = Resolve(await CreateResolverAsync(updatedDocument, provider.Object), "TextField");

        Assert.Equal("Content:2", updated.Location);
    }

    private static async Task<PlacementInfo> ResolveAsync(params PlacementNode[] nodes)
    {
        var document = new PlacementsDocument();
        document.Placements["TextField"] = nodes;

        return Resolve(await CreateResolverAsync(document), "TextField");
    }

    private static Task<IPlacementInfoResolver> CreateResolverAsync(PlacementsDocument document, params IPlacementNodeFilterProvider[] filterProviders)
    {
        var store = new Mock<IPlacementStore>();
        store.Setup(placementStore => placementStore.GetPlacementsAsync()).ReturnsAsync(document);

        return new PlacementProvider(new PlacementsManager(store.Object), filterProviders)
            .BuildPlacementInfoResolverAsync(Mock.Of<IBuildShapeContext>());
    }

    private static PlacementInfo Resolve(IPlacementInfoResolver resolver, string shapeType)
        => resolver.ResolvePlacement(new ShapePlacementContext(shapeType, "Edit", differentiator: string.Empty, zoneShape: null));
}
