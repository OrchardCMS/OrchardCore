using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Alias",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The alias module enables content items to have custom logical identifier.",
    Dependencies = ["OrchardCore.ContentTypes"],
    Category = "Content Management"
)]

[assembly: FeatureVideo("OrchardCore.Alias", "Alias Part: Give Content Items a Stable Name", "https://www.youtube.com/watch?v=JrAnXKPkCxg")]
