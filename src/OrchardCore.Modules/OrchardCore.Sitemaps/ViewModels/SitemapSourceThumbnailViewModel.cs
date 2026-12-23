using OrchardCore.Sitemaps.Models;

namespace OrchardCore.Sitemaps.ViewModels;

/// <summary>
/// The model of the <c>SitemapSource_Thumbnail</c> shape, which renders a type of source that can be added to a sitemap.
/// </summary>
public class SitemapSourceThumbnailViewModel
{
    /// <summary>
    /// The ID of the sitemap the source is added to.
    /// </summary>
    public string SitemapId { get; set; }

    public SitemapSource SitemapSource { get; set; }

    /// <summary>
    /// The name of the type of source.
    /// </summary>
    public string SitemapSourceType { get; set; }
}
