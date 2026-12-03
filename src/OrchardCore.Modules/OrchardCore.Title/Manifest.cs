using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Title",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The title module enables content items to have titles.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/content/urls-and-homepage/",
    Dependencies = ["OrchardCore.Contents"],
    Category = "Content Management"
)]
