using OrchardCore.Seo;
using OrchardCore.Settings;
using OrchardCore.Sitemaps.Models;

namespace OrchardCore.Sitemaps.Services;

/// <summary>
/// Adds the addresses of the enabled sitemaps to the <c>robots.txt</c> file, when
/// <see cref="SitemapsRobotsSettings.IncludeSitemaps"/> is set and the site has a base URL.
/// </summary>
public sealed class SitemapsRobotsHandler : IRobotsHandler
{
    private readonly ISitemapManager _sitemapManager;
    private readonly ISiteService _siteService;

    /// <summary>
    /// Initializes a new instance of the <see cref="SitemapsRobotsHandler"/> class.
    /// </summary>
    /// <param name="sitemapManager">The sitemap manager.</param>
    /// <param name="siteService">The site service.</param>
    public SitemapsRobotsHandler(
        ISitemapManager sitemapManager,
        ISiteService siteService)
    {
        _sitemapManager = sitemapManager;
        _siteService = siteService;
    }

    /// <inheritdoc/>
    public async Task BuildAsync(RobotsBuilder builder)
    {
        var site = await _siteService.GetSiteSettingsAsync();

        if (string.IsNullOrEmpty(site.BaseUrl))
        {
            // Sitemap addresses must be absolute, which needs the base URL of the site.
            return;
        }

        if (!site.TryGet<SitemapsRobotsSettings>(out var settings) || !settings.IncludeSitemaps)
        {
            return;
        }

        var baseUrl = site.BaseUrl.TrimEnd('/');

        var sitemaps = await _sitemapManager.GetSitemapsAsync();

        var sitemapIds = new HashSet<string>();

        // First we add sitemap indexes since they contain other sitemaps.
        // We don't have to add a sitemap, if it is already included in an enabled index.
        foreach (var sitemap in sitemaps.OfType<SitemapIndex>())
        {
            if (!sitemap.Enabled)
            {
                continue;
            }

            builder.AddSitemap($"{baseUrl}/{sitemap.Path}");

            sitemapIds.Add(sitemap.SitemapId);

            foreach (var source in sitemap.SitemapSources.Cast<SitemapIndexSource>())
            {
                foreach (var containedSitemapId in source.ContainedSitemapIds)
                {
                    sitemapIds.Add(containedSitemapId);
                }
            }
        }

        // Add any sitemaps that do not belong to an enabled index.
        foreach (var sitemap in sitemaps.OfType<Sitemap>())
        {
            if (!sitemap.Enabled || !sitemapIds.Add(sitemap.SitemapId))
            {
                continue;
            }

            builder.AddSitemap($"{baseUrl}/{sitemap.Path}");
        }
    }
}
