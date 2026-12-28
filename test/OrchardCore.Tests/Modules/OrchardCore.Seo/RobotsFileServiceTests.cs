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
        var service = new RobotsFileService([new TestStaticFileProvider(staticContent)], [], [provider]);

        // Act
        var robotsFile = await service.GetAsync();

        // Assert
        Assert.True(robotsFile.IsStaticFile);
        Assert.Null(robotsFile.Content);
        Assert.Equal(staticContent, await robotsFile.ReadContentAsync(TestContext.Current.CancellationToken));
        Assert.Equal(0, provider.Calls);
    }

    [Fact]
    public async Task GetAsync_NoStaticFile_MergesProvidersInReverseOrder()
    {
        // Arrange
        var service = new RobotsFileService(
            [new TestStaticFileProvider(null)],
            [],
            [
                new TestRobotsProvider("User-agent: BotA" + NewLine + "Disallow: /a"),
                new TestRobotsProvider("User-agent: BotB" + NewLine + "Disallow: /b"),
            ]);

        // Act
        var robotsFile = await service.GetAsync();

        // Assert
        Assert.False(robotsFile.IsStaticFile);
        Assert.Null(robotsFile.StaticFile);
        Assert.Equal("User-agent: BotB\nDisallow: /b\n\nUser-agent: BotA\nDisallow: /a\n", robotsFile.Content);
        Assert.Equal(robotsFile.Content, await robotsFile.ReadContentAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task GetAsync_Handlers_RunInOrderBeforeProviders()
    {
        // Arrange
        var service = new RobotsFileService(
            [new TestStaticFileProvider(null)],
            [
                new TestRobotsHandler(b => b.ForUserAgent("BotA").Disallow("/a")),
                new TestRobotsHandler(b => b.ForAllUserAgents().Disallow("/from-handler")),
            ],
            [new TestRobotsProvider("Disallow: /from-provider")]);

        // Act
        var robotsFile = await service.GetAsync();

        // Assert
        Assert.Equal(
            "User-agent: BotA\nDisallow: /a\n\nUser-agent: *\nDisallow: /from-handler\nDisallow: /from-provider\n",
            robotsFile.Content);
    }

    [Fact]
    public async Task GetAsync_EmptyProviders_AreSkipped()
    {
        // Arrange
        var service = new RobotsFileService(
            [new TestStaticFileProvider(null)],
            [],
            [
                new TestRobotsProvider(null),
                new TestRobotsProvider("  User-agent: *  " + NewLine),
                new TestRobotsProvider(string.Empty),
                new TestRobotsProvider(" " + NewLine + " "),
            ]);

        // Act
        var robotsFile = await service.GetAsync();

        // Assert
        Assert.Equal("User-agent: *\n", robotsFile.Content);
    }

    [Fact]
    public async Task GetAsync_NoProviders_ReturnsEmptyContent()
    {
        // Arrange
        var service = new RobotsFileService([new TestStaticFileProvider(null)], [], []);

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
            [],
            [new TestRobotsProvider("Disallow: /generated")]);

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
            [],
            [new TestRobotsProvider("Disallow: /generated")]);

        // Act
        var robotsFile = await service.GetAsync();

        // Assert
        Assert.False(robotsFile.IsStaticFile);
        Assert.Equal("User-agent: *\nDisallow: /generated\n", robotsFile.Content);
    }
}
