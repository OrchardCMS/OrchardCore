using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.ResourceManagement;

namespace OrchardCore.Settings;

public class ResourceOptionsConfiguration : IPostConfigureOptions<ResourceOptions>
{
    private readonly ISiteService _siteService;
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ResourceOptionsConfiguration"/> class.
    /// </summary>
    /// <remarks>
    /// Kept for compatibility with 3.0.1. The missing services are resolved from the current shell scope.
    /// </remarks>
    public ResourceOptionsConfiguration(
        ISiteService siteService)
        : this(
            siteService,
            ShellScope.Services?.GetService<ILogger<ResourceOptionsConfiguration>>() ?? NullLogger<ResourceOptionsConfiguration>.Instance)
    {
    }

    [ActivatorUtilitiesConstructor]
    public ResourceOptionsConfiguration(ISiteService siteService, ILogger<ResourceOptionsConfiguration> logger)
    {
        _siteService = siteService;
        _logger = logger;
    }

    public void PostConfigure(string name, ResourceOptions options)
    {
        var site = _siteService.GetSiteSettings();

        options.ResourceDebugMode = site.ResourceDebugMode;
        options.UseCdn = site.UseCdn;
        options.CdnBaseUrl = GetCdnBaseUrl(site.CdnBaseUrl);
        options.AppendVersion = site.AppendVersion;
    }

    private string GetCdnBaseUrl(string cdnBaseUrl)
    {
        if (string.IsNullOrWhiteSpace(cdnBaseUrl))
        {
            return null;
        }

        // The CDN base URL is written unencoded in the tags of scripts and stylesheets. A stored value that could inject
        // markup, set by a recipe, a deployment or before it was validated, is ignored.
        if (!SiteUrlValidator.IsSafeToRender(cdnBaseUrl))
        {
            _logger.LogWarning("The CDN base URL of the site settings is ignored, as it contains characters that aren't allowed in a URL or a scheme other than HTTP or HTTPS.");

            return null;
        }

        return cdnBaseUrl;
    }
}
