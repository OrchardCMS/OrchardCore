using System.Text;
using OrchardCore.Modules.FileProviders;

namespace OrchardCore.Seo.Services;

/// <summary>
/// The default <see cref="IRobotsFileService"/>, which serves the static <c>robots.txt</c> file of the tenant when there
/// is one, and otherwise joins the content of the <see cref="IRobotsProvider"/> services.
/// </summary>
public sealed class RobotsFileService : IRobotsFileService
{
    private readonly IStaticFileProvider _staticFileProvider;
    private readonly IEnumerable<IRobotsProvider> _robotsProviders;

    /// <summary>
    /// Initializes a new instance of the <see cref="RobotsFileService"/> class.
    /// </summary>
    /// <param name="staticFileProvider">The provider of the static files of the tenant.</param>
    /// <param name="robotsProviders">The services contributing to the generated content.</param>
    public RobotsFileService(
        IStaticFileProvider staticFileProvider,
        IEnumerable<IRobotsProvider> robotsProviders)
    {
        _staticFileProvider = staticFileProvider;
        _robotsProviders = robotsProviders;
    }

    /// <inheritdoc/>
    public async Task<RobotsFile> GetAsync()
    {
        var file = _staticFileProvider.GetFileInfo(SeoConstants.RobotsFileName);

        if (file.Exists)
        {
            return RobotsFile.FromStaticFile(file);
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
