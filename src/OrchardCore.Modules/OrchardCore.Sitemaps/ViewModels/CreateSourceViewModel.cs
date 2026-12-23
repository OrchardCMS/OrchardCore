using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.DisplayManagement;
using OrchardCore.Sitemaps.Models;

namespace OrchardCore.Sitemaps.ViewModels;

public class CreateSourceViewModel
{
    public string SitemapId { get; set; }
    public string SitemapSourceId { get; set; }
    public string SitemapSourceType { get; set; }
    public Shape Editor { get; set; }

    [BindNever]
    public SitemapSource SitemapSource { get; set; }

}
