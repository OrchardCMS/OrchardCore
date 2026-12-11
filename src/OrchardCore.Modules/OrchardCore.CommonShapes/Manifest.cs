using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Common Shapes",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/design/templates-and-placements/",
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "Provides reusable UI shape templates shared across modules.",
    Category = "Infrastructure",
    IsAlwaysEnabled = true
)]
