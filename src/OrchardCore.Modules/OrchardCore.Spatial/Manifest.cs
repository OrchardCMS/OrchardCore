using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Spatial",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "This feature provides the ability to provide spatial locations to content items.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/content/fields/",
    Dependencies = ["OrchardCore.ContentTypes", "OrchardCore.Lucene"],
    Category = "Content Management"
)]
