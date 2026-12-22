using OrchardCore.DisplayManagement;
using OrchardCore.Sitemaps.Models;

namespace OrchardCore.Sitemaps.ViewModels;

public class DisplaySitemapViewModel
{
    public SitemapType Sitemap { get; set; }
    public IEnumerable<Shape> Items { get; set; }
    public IDictionary<string, Shape> Thumbnails { get; set; }
}
