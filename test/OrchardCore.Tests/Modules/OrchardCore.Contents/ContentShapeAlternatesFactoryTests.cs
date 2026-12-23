using OrchardCore.Contents;

namespace OrchardCore.Tests.Modules.OrchardCore.Contents;

public class ContentShapeAlternatesFactoryTests
{
    [Fact]
    public void GetAlternates_SameKey_ReturnsCachedInstance()
        => Assert.Same(
            ContentShapeAlternatesFactory.GetAlternates("BlogPost", "Summary"),
            ContentShapeAlternatesFactory.GetAlternates("BlogPost", "Summary"));

    [Fact]
    public void GetAlternates_ContentTypeAndDisplayType_OrdersThemFromLeastToMostSpecific()
        => Assert.Equal(
            ["Content_Summary", "Content__BlogPost", "Content_Summary__BlogPost"],
            ContentShapeAlternatesFactory.GetAlternates("BlogPost", "Summary"));
}
