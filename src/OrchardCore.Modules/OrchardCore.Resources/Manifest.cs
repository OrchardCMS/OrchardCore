using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Resources",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The Resources module allows you to declare scripts and stylesheets.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/settings/general/",
    Category = "Theming",
    IsAlwaysEnabled = true
)]
