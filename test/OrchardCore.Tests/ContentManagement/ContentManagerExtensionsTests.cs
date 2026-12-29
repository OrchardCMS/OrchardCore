using OrchardCore.ContentManagement;

namespace OrchardCore.Tests.ContentManagement;

public class ContentManagerExtensionsTests
{
    [Fact]
    public async Task GetAsync_UnknownContentItemWithJsonPath_ReturnsNull()
    {
        var contentManager = Mock.Of<IContentManager>(manager =>
            manager.GetAsync("unknown", It.IsAny<VersionOptions>()) == Task.FromResult<ContentItem>(null));

        Assert.Null(await contentManager.GetAsync("unknown", "BagPart.ContentItems[0]"));
    }
}
