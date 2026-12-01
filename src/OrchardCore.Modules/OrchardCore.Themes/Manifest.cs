using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Themes",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The Themes modules allows you to specify the Front and the Admin theme.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/design/themes/",
    Dependencies = ["OrchardCore.Admin"],
    Category = "Theming"
)]
