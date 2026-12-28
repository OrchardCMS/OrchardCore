using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Alias",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The alias module enables content items to have custom logical identifier.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/content/urls-and-homepage/",
    Dependencies = ["OrchardCore.ContentTypes"],
    Category = "Content Management"
)]
