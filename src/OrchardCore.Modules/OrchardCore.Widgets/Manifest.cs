using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Widgets",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = "OrchardCore.Widgets",
    Name = "Widgets",
    Description = "Provides a part allowing content items to render Widgets in theme zones.",
    Dependencies = ["OrchardCore.ContentTypes"],
    Category = "Content"
)]

[assembly: FeatureVideo("OrchardCore.Widgets", "Widgets: Add Content Blocks to Your Pages", "https://www.youtube.com/watch?v=rJ0HfwwpFCg")]
