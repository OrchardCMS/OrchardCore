using OrchardCore.Seo;
using OrchardCore.Seo.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.Seo;

public class RobotsFileServiceTests
{
    private static readonly string NewLine = System.Environment.NewLine;

    [Fact]
    public async Task GetAsync_StaticFileExists_ReturnsStaticFile()
    {
        // Arrange
        var staticContent = "User-agent: *" + NewLine + "Disallow: /static";
        var provider = new TestRobotsProvider("User-agent: *");
        var service = new RobotsFileService([new TestStaticFileProvider(staticContent)], [provider]);

        // Act
        var robotsFile = await service.GetAsync();

        // Assert
        Assert.True(robotsFile.IsStaticFile);
        Assert.Null(robotsFile.Content);
        Assert.Equal(staticContent, await robotsFile.ReadContentAsync(TestContext.Current.CancellationToken));
        Assert.Equal(0, provider.Calls);
    }

    [Fact]
    public async Task GetAsync_NoStaticFile_JoinsProvidersInReverseOrder()
    {
        // Arrange
        var service = new RobotsFileService(
            [new TestStaticFileProvider(null)],
            [
                new TestRobotsProvider("Sitemap: https://localhost/sitemap.xml"),
                new TestRobotsProvider("User-agent: *" + NewLine + "Disallow: /Admin"),
            ]);

        // Act
        var robotsFile = await service.GetAsync();

        // Assert
        Assert.False(robotsFile.IsStaticFile);
        Assert.Null(robotsFile.StaticFile);
        Assert.Equal(
            "User-agent: *" + NewLine +
            "Disallow: /Admin" + NewLine +
            "Sitemap: https://localhost/sitemap.xml" + NewLine,
            robotsFile.Content);
        Assert.Equal(robotsFile.Content, await robotsFile.ReadContentAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task GetAsync_EmptyProviders_AreSkipped()
    {
        // Arrange
        var service = new RobotsFileService(
            [new TestStaticFileProvider(null)],
            [
                new TestRobotsProvider(null),
                new TestRobotsProvider("  User-agent: *  " + NewLine),
                new TestRobotsProvider(string.Empty),
                new TestRobotsProvider(" " + NewLine + " "),
            ]);

        // Act
        var robotsFile = await service.GetAsync();

        // Assert
        Assert.Equal("User-agent: *" + NewLine, robotsFile.Content);
    }

    [Fact]
    public async Task GetAsync_NoProviders_ReturnsEmptyContent()
    {
        // Arrange
        var service = new RobotsFileService([new TestStaticFileProvider(null)], []);

        // Act
        var robotsFile = await service.GetAsync();

        // Assert
        Assert.False(robotsFile.IsStaticFile);
        Assert.Equal(string.Empty, robotsFile.Content);
    }

    [Fact]
    public async Task GetAsync_StaticFileInAnyRootProvider_ReturnsStaticFile()
    {
        // Arrange
        var service = new RobotsFileService(
            [
                new TestStaticFileProvider(null),
                new TestStaticFileProvider("User-agent: *"),
                new TestStaticFileProvider(null),
            ],
            [new TestRobotsProvider("Generated")]);

        // Act
        var robotsFile = await service.GetAsync();

        // Assert
        Assert.True(robotsFile.IsStaticFile);
        Assert.Equal("User-agent: *", await robotsFile.ReadContentAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task GetAsync_StaticFileUnderVirtualPathBase_IsIgnored()
    {
        // Arrange
        var service = new RobotsFileService(
            [new TestVirtualPathBaseStaticFileProvider("User-agent: *" + NewLine + "Disallow: /media", "/media")],
            [new TestRobotsProvider("Generated")]);

        // Act
        var robotsFile = await service.GetAsync();

        // Assert
        Assert.False(robotsFile.IsStaticFile);
        Assert.Equal("Generated" + NewLine, robotsFile.Content);
    }
}
