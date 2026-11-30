using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "SEO",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "Provides SEO meta features",
    Category = "Content Management",
    Dependencies =
    [
        "OrchardCore.Contents",
        "OrchardCore.Recipes.Core",
        "OrchardCore.Media",
        "OrchardCore.Shortcodes",
    ]
)]

[assembly: FeatureVideo("OrchardCore.Seo", "SEO Meta: Titles, Descriptions and Social Sharing Cards", "https://www.youtube.com/watch?v=n0WUFjJtl0w")]
[assembly: FeatureVideo("OrchardCore.Seo", "Robots: Tell Search Engines What to Crawl", "https://www.youtube.com/watch?v=BDJ5ziPIOL8")]
