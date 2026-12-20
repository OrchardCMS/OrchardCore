using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;
using OrchardCore.Modules.FileProviders;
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
        var service = new RobotsFileService(new TestStaticFileProvider(staticContent), [provider]);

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
            new TestStaticFileProvider(null),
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
            new TestStaticFileProvider(null),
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
        var service = new RobotsFileService(new TestStaticFileProvider(null), []);

        // Act
        var robotsFile = await service.GetAsync();

        // Assert
        Assert.False(robotsFile.IsStaticFile);
        Assert.Equal(string.Empty, robotsFile.Content);
    }

    private sealed class TestRobotsProvider : IRobotsProvider
    {
        private readonly string _content;

        public TestRobotsProvider(string content)
        {
            _content = content;
        }

        public int Calls { get; private set; }

        public Task<string> GetContentAsync()
        {
            Calls++;

            return Task.FromResult(_content);
        }
    }

    private sealed class TestStaticFileProvider : IStaticFileProvider
    {
        private readonly string _robotsContent;

        public TestStaticFileProvider(string robotsContent)
        {
            _robotsContent = robotsContent;
        }

        public IDirectoryContents GetDirectoryContents(string subpath) => NotFoundDirectoryContents.Singleton;

        public IFileInfo GetFileInfo(string subpath)
            => _robotsContent is not null && subpath == SeoConstants.RobotsFileName
            ? new TestFileInfo(subpath, _robotsContent)
            : new NotFoundFileInfo(subpath);

        public IChangeToken Watch(string filter) => NullChangeToken.Singleton;
    }

    private sealed class TestFileInfo : IFileInfo
    {
        private readonly byte[] _content;

        public TestFileInfo(string name, string content)
        {
            Name = name;
            _content = Encoding.UTF8.GetBytes(content);
        }

        public bool Exists => true;

        public long Length => _content.Length;

        public string PhysicalPath => null;

        public string Name { get; }

        public DateTimeOffset LastModified => DateTimeOffset.UnixEpoch;

        public bool IsDirectory => false;

        public Stream CreateReadStream() => new MemoryStream(_content);
    }
}
