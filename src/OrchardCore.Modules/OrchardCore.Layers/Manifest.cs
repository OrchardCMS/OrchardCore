using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Layers",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/design/widgets-and-layers/",
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = "OrchardCore.Layers.Core",
    Name = "Layers Core Services",
    Description = "Renders the widgets of the layers and provides the services to manage them, without the admin pages.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "reference/modules/Layers/#core-feature",
    Dependencies =
    [
        "OrchardCore.Widgets",
        "OrchardCore.Scripting",
        "OrchardCore.Rules",
    ],
    Category = "Content",
    EnabledByDependencyOnly = true
)]

[assembly: Feature(
    Id = "OrchardCore.Layers",
    Name = "Layers",
    Description = "Enables users to render Widgets across pages of the site based on conditions.",
    Dependencies =
    [
        "OrchardCore.Layers.Core",
        "OrchardCore.Widgets",
        "OrchardCore.Scripting",
        "OrchardCore.Rules",
    ],
    Category = "Content"
)]
