using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Placements",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = "OrchardCore.Placements",
    Name = "Placements",
    Description = "The Placements module provides a way to define shape placement in admin UI.",
    Category = "Development"
)]

[assembly: Feature(
    Id = "OrchardCore.Placements.FileStorage",
    Name = "Placements file storage",
    Description = "Stores Placements in a local file.",
    Dependencies = ["OrchardCore.Placements"],
    Category = "Development"
)]

[assembly: FeatureVideo("OrchardCore.Placements", "Placements Module: Edit Placement From the Admin", "https://www.youtube.com/watch?v=G1T_-wch6gE")]
