using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Auto Setup",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The auto setup module allows to automatically install the application / tenants",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/getting-started/setting-up-a-site/",
    Dependencies = ["OrchardCore.Setup"],
    Category = "Infrastructure"
)]
