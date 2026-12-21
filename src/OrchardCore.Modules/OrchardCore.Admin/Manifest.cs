using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Admin",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "Creates an admin section for the site.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/getting-started/finding-your-way/",
    Category = "Infrastructure",
    Dependencies =
    [
        "OrchardCore.Navigation",
        "OrchardCore.Resources",
        "OrchardCore.Settings",
    ]
)]
