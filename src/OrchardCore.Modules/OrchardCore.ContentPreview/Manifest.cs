using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Content Preview",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The content Preview module enables live content edition and content preview.",
    Dependencies = ["OrchardCore.Contents"],
    Category = "Content Management"
)]

[assembly: FeatureVideo("OrchardCore.ContentPreview", "Content Preview: See Your Changes Before You Publish", "https://www.youtube.com/watch?v=4pEEdtzAkXs")]
