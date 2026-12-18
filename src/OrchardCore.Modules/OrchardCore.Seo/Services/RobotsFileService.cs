using System.Text;
using OrchardCore.Modules.FileProviders;

namespace OrchardCore.Seo.Services;

/// <summary>
/// The default <see cref="IRobotsFileService"/>, which serves the static <c>robots.txt</c> file of the tenant when there
/// is one, and otherwise joins the content of the <see cref="IRobotsProvider"/> services.
/// </summary>
/// <remarks>
/// The static file is looked up in every <see cref="IStaticFileProvider"/> that serves its files at the root of the
/// tenant, for instance the one of the 'Static File Provider' feature. The providers having a virtual path base, like
/// the media, serve their files under that path, so their <c>robots.txt</c> file isn't the one at <c>/robots.txt</c>.
/// </remarks>
public sealed class RobotsFileService : IRobotsFileService
{
    private readonly IEnumerable<IStaticFileProvider> _staticFileProviders;
    private readonly IEnumerable<IRobotsProvider> _robotsProviders;

    /// <summary>
    /// Initializes a new instance of the <see cref="RobotsFileService"/> class.
    /// </summary>
    /// <param name="staticFileProviders">The providers of the static files of the tenant.</param>
    /// <param name="robotsProviders">The services contributing to the generated content.</param>
    public RobotsFileService(
        IEnumerable<IStaticFileProvider> staticFileProviders,
        IEnumerable<IRobotsProvider> robotsProviders)
    {
        _staticFileProviders = staticFileProviders;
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

        var content = new StringBuilder();

        foreach (var provider in _robotsProviders.Reverse())
        {
            var item = (await provider.GetContentAsync())?.Trim();

            if (string.IsNullOrEmpty(item))
            {
                continue;
            }

            content.AppendLine(item);
        }

        return RobotsFile.FromContent(content.ToString());
    }
}
