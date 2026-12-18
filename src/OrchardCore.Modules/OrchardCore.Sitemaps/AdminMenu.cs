using Microsoft.Extensions.Localization;
using OrchardCore.Navigation;

namespace OrchardCore.Sitemaps;

public sealed class AdminMenu : AdminNavigationProvider
{
    internal readonly IStringLocalizer S;

    public AdminMenu(IStringLocalizer<AdminMenu> stringLocalizer)
    {
        S = stringLocalizer;
    }

    protected override ValueTask BuildAsync(NavigationBuilder builder)
    {
        builder
            .Add(S["Tools"], tools => tools
                .Add(S["Search engine optimization"], S["Search engine optimization"].PrefixPosition(), seo => seo
                    .Permission(SitemapsPermissions.ManageSitemaps)
                    .Add(S["Sitemaps"], S["Sitemaps"].PrefixPosition("1"), sitemaps => sitemaps
                        .Action("List", "Admin", "OrchardCore.Sitemaps")
                        .LocalNav()
                    )
                    .Add(S["Sitemap indexes"], S["Sitemap indexes"].PrefixPosition("2"), indexes => indexes
                        .Action("List", "SitemapIndex", "OrchardCore.Sitemaps")
                        .LocalNav()
                    )
                    .Add(S["Sitemaps cache"], S["Sitemaps cache"].PrefixPosition("3"), cache => cache
                        .Action("List", "SitemapCache", "OrchardCore.Sitemaps")
                        .LocalNav()
                    )
                )
            );

        return ValueTask.CompletedTask;
    }
}
