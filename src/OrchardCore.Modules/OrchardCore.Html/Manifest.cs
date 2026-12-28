using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Html",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The Html module enables content items to have Html bodies.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/content/editing-text/",
    Dependencies = ["OrchardCore.ContentTypes", "OrchardCore.Shortcodes"],
    Category = "Content Management"
)]
