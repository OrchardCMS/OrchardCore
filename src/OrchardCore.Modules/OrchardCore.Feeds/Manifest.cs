using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Feeds",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "Adds feeds capabilities.",
    Category = "Content"
)]

[assembly: FeatureVideo("OrchardCore.Feeds", "Feeds: Publish an RSS Feed of Your Content", "https://www.youtube.com/watch?v=CbMGEGMzUcE")]
