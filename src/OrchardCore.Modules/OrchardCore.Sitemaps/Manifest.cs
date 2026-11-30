using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Sitemaps",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = "OrchardCore.Sitemaps",
    Name = "Sitemaps",
    Description = "Provides dynamic sitemap generation services.",
    Dependencies =
    [
        "OrchardCore.Contents",
    ],
    Category = "Content Management"
)]

[assembly: Feature(
    Id = "OrchardCore.Sitemaps.RazorPages",
    Name = "Sitemaps for Decoupled Razor Pages",
    Description = "Provides decoupled razor pages support for dynamic sitemap generation.",
    Dependencies =
    [
        "OrchardCore.Sitemaps"
    ],
    Category = "Content Management"
)]

[assembly: Feature(
    Id = "OrchardCore.Sitemaps.Cleanup",
    Name = "Sitemaps Cleanup",
    Description = "Cleanup sitemap cache files through a background task.",
    Dependencies =
    [
        "OrchardCore.Sitemaps"
    ],
    Category = "Content Management"
)]

[assembly: FeatureVideo("OrchardCore.Sitemaps", "Sitemaps: Help Search Engines Find Your Pages", "https://www.youtube.com/watch?v=qysbJTqgEzY")]
[assembly: FeatureVideo("OrchardCore.Sitemaps", "Sitemap Indexes and the Sitemaps Cache", "https://www.youtube.com/watch?v=-UlSXMG0xPs")]
[assembly: FeatureVideo("OrchardCore.Sitemaps.RazorPages", "Sitemaps for Localized Content and Razor Pages", "https://www.youtube.com/watch?v=1nxII1bpURA")]
