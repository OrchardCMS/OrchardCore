using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Setup",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The setup module is creating the application's setup experience.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/getting-started/setting-up-a-site/",
    Dependencies = ["OrchardCore.Recipes"],
    Category = "Infrastructure"
)]
