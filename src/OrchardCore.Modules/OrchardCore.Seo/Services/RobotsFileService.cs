using OrchardCore.Modules.FileProviders;

namespace OrchardCore.Seo.Services;

/// <summary>
/// The default <see cref="IRobotsFileService"/>, which serves the static <c>robots.txt</c> file of the tenant when there
/// is one, and otherwise builds the file from the <see cref="IRobotsHandler"/> and <see cref="IRobotsProvider"/>
/// services.
/// </summary>
/// <remarks>
/// The static file is looked up in every <see cref="IStaticFileProvider"/> that serves its files at the root of the
/// tenant, for instance the one of the 'Static File Provider' feature. The providers having a virtual path base, like
/// the media, serve their files under that path, so their <c>robots.txt</c> file isn't the one at <c>/robots.txt</c>.
/// </remarks>
public sealed class RobotsFileService : IRobotsFileService
{
    private readonly IEnumerable<IStaticFileProvider> _staticFileProviders;
    private readonly IEnumerable<IRobotsHandler> _robotsHandlers;
#pragma warning disable CS0618 // IRobotsProvider is obsolete, and still supported.
    private readonly IEnumerable<IRobotsProvider> _robotsProviders;
#pragma warning restore CS0618

    /// <summary>
    /// Initializes a new instance of the <see cref="RobotsFileService"/> class.
    /// </summary>
    /// <param name="staticFileProviders">The providers of the static files of the tenant.</param>
    /// <param name="robotsHandlers">The services adding groups, rules and sitemaps to the generated file.</param>
    /// <param name="robotsProviders">The obsolete services adding text to the generated file.</param>
#pragma warning disable CS0618 // IRobotsProvider is obsolete, and still supported.
    public RobotsFileService(
        IEnumerable<IStaticFileProvider> staticFileProviders,
        IEnumerable<IRobotsHandler> robotsHandlers,
        IEnumerable<IRobotsProvider> robotsProviders)
#pragma warning restore CS0618
    {
        _staticFileProviders = staticFileProviders;
        _robotsHandlers = robotsHandlers;
        _robotsProviders = robotsProviders;
    }

    /// <inheritdoc/>
    public async Task<RobotsFile> GetAsync()
    {
        foreach (var staticFileProvider in _staticFileProviders)
        {
            // A provider with a virtual path base serves its files under that path, e.g. '/media/robots.txt'.
            if (staticFileProvider is IVirtualPathBaseProvider { VirtualPathBase.HasValue: true })
            {
                continue;
            }

            var file = staticFileProvider.GetFileInfo(SeoConstants.RobotsFileName);

            if (file.Exists && !file.IsDirectory)
            {
                return RobotsFile.FromStaticFile(file);
            }
        }

        var builder = new RobotsBuilder();

        foreach (var handler in _robotsHandlers)
        {
            await handler.BuildAsync(builder);
        }

#pragma warning disable CS0618 // IRobotsProvider is obsolete, and still supported.
        foreach (var provider in _robotsProviders.Reverse())
        {
            builder.Parse(await provider.GetContentAsync());
        }
#pragma warning restore CS0618

        return RobotsFile.FromContent(builder.Build());
    }
}
