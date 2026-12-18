using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;
using OrchardCore.Modules.FileProviders;
using OrchardCore.Seo;

namespace OrchardCore.Tests.Modules.OrchardCore.Seo;

#pragma warning disable CS0618 // Tests that the obsolete IRobotsProvider is still supported.
internal sealed class TestRobotsProvider : IRobotsProvider
#pragma warning restore CS0618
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

internal sealed class TestRobotsHandler : IRobotsHandler
{
    private readonly Action<RobotsBuilder> _build;

    public TestRobotsHandler(Action<RobotsBuilder> build)
    {
        _build = build;
    }

    public Task BuildAsync(RobotsBuilder builder)
    {
        _build(builder);

        return Task.CompletedTask;
    }
}

/// <summary>
/// A static file provider holding an optional <c>robots.txt</c> file at its root.
/// </summary>
internal class TestStaticFileProvider : IStaticFileProvider
{
    private readonly string _robotsContent;

    public TestStaticFileProvider(string robotsContent)
    {
        _robotsContent = robotsContent;
    }

    public IDirectoryContents GetDirectoryContents(string subpath) => NotFoundDirectoryContents.Singleton;

    public IFileInfo GetFileInfo(string subpath)
        => _robotsContent is not null && subpath.TrimStart('/') == SeoConstants.RobotsFileName
        ? new TestFileInfo(SeoConstants.RobotsFileName, _robotsContent)
        : new NotFoundFileInfo(subpath);

    public IChangeToken Watch(string filter) => NullChangeToken.Singleton;
}

/// <summary>
/// A static file provider serving its files under a virtual path base, like the media.
/// </summary>
internal sealed class TestVirtualPathBaseStaticFileProvider : TestStaticFileProvider, IVirtualPathBaseProvider
{
    public TestVirtualPathBaseStaticFileProvider(string robotsContent, string virtualPathBase)
        : base(robotsContent)
    {
        VirtualPathBase = virtualPathBase;
    }

    public PathString VirtualPathBase { get; }
}

internal sealed class TestFileInfo : IFileInfo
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
