using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Title",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The title module enables content items to have titles.",
    Dependencies = ["OrchardCore.Contents"],
    Category = "Content Management"
)]

[assembly: FeatureVideo("OrchardCore.Title", "Title Part: Titles, Generated Titles and Display Text", "https://www.youtube.com/watch?v=Ah_1UmINVcU")]
