using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Markdown",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The markdown module enables content items to have markdown editors.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/content/editing-text/",
    Dependencies = ["OrchardCore.ContentTypes", "OrchardCore.Shortcodes"],
    Category = "Content Management"
)]
