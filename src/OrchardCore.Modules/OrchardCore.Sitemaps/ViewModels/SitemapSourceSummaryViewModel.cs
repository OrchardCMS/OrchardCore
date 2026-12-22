using OrchardCore.Sitemaps.Models;

namespace OrchardCore.Sitemaps.ViewModels;

/// <summary>
/// The model of the <c>SitemapSource_SummaryAdmin</c> shape, which renders a source of a sitemap.
/// </summary>
public class SitemapSourceSummaryViewModel
{
    public string SitemapId { get; set; }

    public SitemapSource SitemapSource { get; set; }
}
