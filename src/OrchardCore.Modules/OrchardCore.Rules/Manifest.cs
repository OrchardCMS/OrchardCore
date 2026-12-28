using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Rules",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/design/widgets-and-layers/",
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = "OrchardCore.Rules",
    Name = "Rules",
    Description = "The Rules module adds rule building capabilities.",
    Dependencies =
    [
        "OrchardCore.Scripting",
    ],
    Category = "Infrastructure"
)]
