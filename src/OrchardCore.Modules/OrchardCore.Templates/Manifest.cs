using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Templates",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/design/templates-and-placements/",
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = "OrchardCore.Templates",
    Name = "Templates",
    Description = "The Templates module provides a way to write custom shape templates from the admin.",
    Dependencies = ["OrchardCore.Liquid"],
    Category = "Development"
)]

[assembly: Feature(
    Id = "OrchardCore.AdminTemplates",
    Name = "Admin Templates",
    Description = "The Admin Templates module provides a way to write custom admin shape templates.",
    Dependencies = ["OrchardCore.Templates"],
    Category = "Development"
)]

[assembly: Feature(
    Id = "OrchardCore.Templates.Assisted",
    Name = "Assisted Templates",
    Description = "Lists the templates of the themes and features to view and clone them, from the Templates and Admin Templates lists.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "reference/modules/Templates/#assisted-templates",
    Dependencies = ["OrchardCore.Templates"],
    Category = "Development"
)]

[assembly: Feature(
    Id = "OrchardCore.Templates.ShapeTracing",
    Name = "Shape Tracing",
    Description = "Inspects the shapes a content item renders, with their templates and alternates, and suggests the alternates of the templates for the content types.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "reference/modules/Templates/#inspect-content",
    Dependencies = ["OrchardCore.Templates.Assisted", "OrchardCore.Contents", "OrchardCore.ContentFields"],
    Category = "Development"
)]
