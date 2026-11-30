using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Spatial",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "This feature provides the ability to provide spatial locations to content items.",
    Dependencies = ["OrchardCore.ContentTypes", "OrchardCore.Lucene"],
    Category = "Content Management"
)]

[assembly: FeatureVideo("OrchardCore.Spatial", "Geo Point Field: Add Locations to Content Items", "https://www.youtube.com/watch?v=NyJDG0sIVs8")]
