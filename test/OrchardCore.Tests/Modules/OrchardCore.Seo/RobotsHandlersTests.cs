using OrchardCore.Admin;
using OrchardCore.Entities;
using OrchardCore.Seo;
using OrchardCore.Seo.Services;
using OrchardCore.Settings;
using OrchardCore.Sitemaps.Models;
using OrchardCore.Sitemaps.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.Seo;

public class RobotsHandlersTests
{
    [Fact]
    public async Task SiteSettingsHandler_DefaultSettings_AddsAllUserAgentsGroupWithAdmin()
    {
        // Arrange
        var handler = CreateSiteSettingsHandler(new RobotsSettings());
        var builder = new RobotsBuilder();

        // Act
        await handler.BuildAsync(builder);

        // Assert
        Assert.Equal("User-agent: *\nDisallow: /Admin\n", builder.Build());
    }

    [Fact]
    public async Task SiteSettingsHandler_AdditionalRules_AreMergedIntoGroups()
    {
        // Arrange
        var handler = CreateSiteSettingsHandler(new RobotsSettings
        {
            AdditionalRules = "Disallow: /search\r\n\r\nUser-agent: ExampleBot\r\nDisallow: /\r\nSitemap: https://localhost/news.xml",
        });
        var builder = new RobotsBuilder();

        // Act
        await handler.BuildAsync(builder);

        // Assert
        Assert.Equal(
            "User-agent: *\nDisallow: /Admin\nDisallow: /search\n\nUser-agent: ExampleBot\nDisallow: /\n\nSitemap: https://localhost/news.xml\n",
            builder.Build());
    }

    [Fact]
    public async Task SiteSettingsHandler_AdminRuleWithoutAllowAll_IsWrittenInAllUserAgentsGroup()
    {
        // Arrange: before, the rule was written before any 'User-agent' line, where robots ignore it.
        var handler = CreateSiteSettingsHandler(new RobotsSettings { AllowAllAgents = false, DisallowAdmin = true });
        var builder = new RobotsBuilder();

        // Act
        await handler.BuildAsync(builder);

        // Assert
        Assert.Equal("User-agent: *\nDisallow: /Admin\n", builder.Build());
    }

    [Fact]
    public async Task SiteSettingsHandler_NoRules_AddsNothing()
    {
        // Arrange
        var handler = CreateSiteSettingsHandler(new RobotsSettings { AllowAllAgents = false, DisallowAdmin = false });
        var builder = new RobotsBuilder();

        // Act
        await handler.BuildAsync(builder);

        // Assert
        Assert.Equal(string.Empty, builder.Build());
    }

    [Fact]
    public async Task SitemapsHandler_EnabledSitemaps_AddsIndexesAndSitemapsOutsideThem()
    {
        // Arrange
        var site = new SiteSettings { BaseUrl = "https://localhost/" };
        site.Put(new SitemapsRobotsSettings { IncludeSitemaps = true });

        var sitemaps = new SitemapType[]
        {
            new Sitemap { SitemapId = "in-index", Path = "blog.xml" },
            new Sitemap { SitemapId = "alone", Path = "/pages.xml" },
            new Sitemap { SitemapId = "disabled", Path = "disabled.xml", Enabled = false },
            new SitemapIndex
            {
                SitemapId = "index",
                Path = "sitemap.xml",
                SitemapSources = [new SitemapIndexSource { ContainedSitemapIds = ["in-index"] }],
            },
        };

        var handler = new SitemapsRobotsHandler(CreateSitemapManager(sitemaps), CreateSiteService(site));
        var builder = new RobotsBuilder();

        // Act
        await handler.BuildAsync(builder);

        // Assert
        Assert.Equal(["https://localhost/sitemap.xml", "https://localhost/pages.xml"], builder.Sitemaps);
        Assert.Empty(builder.Groups);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("https://localhost", false)]
    public async Task SitemapsHandler_NoBaseUrlOrNotIncluded_AddsNothing(string baseUrl, bool includeSitemaps)
    {
        // Arrange
        var site = new SiteSettings { BaseUrl = baseUrl };
        site.Put(new SitemapsRobotsSettings { IncludeSitemaps = includeSitemaps });

        var handler = new SitemapsRobotsHandler(
            CreateSitemapManager([new Sitemap { SitemapId = "alone", Path = "pages.xml" }]),
            CreateSiteService(site));
        var builder = new RobotsBuilder();

        // Act
        await handler.BuildAsync(builder);

        // Assert
        Assert.Empty(builder.Sitemaps);
    }

    [Fact]
    public async Task RobotsFileService_HandlersAndProviders_BuildOneFile()
    {
        // Arrange: the settings of the site, the sitemaps, then a text provider adding a rule to the '*' group.
        var site = new SiteSettings { BaseUrl = "https://localhost" };
        site.Put(new RobotsSettings());
        site.Put(new SitemapsRobotsSettings { IncludeSitemaps = true });

        var service = new RobotsFileService(
            [new TestStaticFileProvider(null)],
            [
                CreateSiteSettingsHandler(site),
                new SitemapsRobotsHandler(CreateSitemapManager([new Sitemap { SitemapId = "s", Path = "sitemap.xml" }]), CreateSiteService(site)),
            ],
            [new TestRobotsProvider("Disallow: /private")]);

        // Act
        var robotsFile = await service.GetAsync();

        // Assert
        Assert.Equal(
            "User-agent: *\nDisallow: /Admin\nDisallow: /private\n\nSitemap: https://localhost/sitemap.xml\n",
            robotsFile.Content);
    }

    private static SiteSettingsRobotsHandler CreateSiteSettingsHandler(RobotsSettings settings)
    {
        var site = new SiteSettings();
        site.Put(settings);

        return CreateSiteSettingsHandler(site);
    }

    private static SiteSettingsRobotsHandler CreateSiteSettingsHandler(ISite site)
        => new(CreateSiteService(site), Options.Create(new AdminOptions()));

    private static ISiteService CreateSiteService(ISite site)
    {
        var siteService = new Mock<ISiteService>();
        siteService.Setup(s => s.GetSiteSettingsAsync()).ReturnsAsync(site);

        return siteService.Object;
    }

    private static ISitemapManager CreateSitemapManager(IEnumerable<SitemapType> sitemaps)
    {
        var sitemapManager = new Mock<ISitemapManager>();
        sitemapManager.Setup(m => m.GetSitemapsAsync()).ReturnsAsync(sitemaps);

        return sitemapManager.Object;
    }
}
