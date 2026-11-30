using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Templates",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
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
    Dependencies = ["OrchardCore.Templates"],
    Category = "Development"
)]

[assembly: Feature(
    Id = "OrchardCore.Templates.ShapeTracing",
    Name = "Shape Tracing",
    Description = "Inspects the shapes a content item renders, with their templates and alternates, and suggests the alternates of the templates for the content types.",
    Dependencies = ["OrchardCore.Templates.Assisted", "OrchardCore.Contents", "OrchardCore.ContentFields"],
    Category = "Development"
)]

[assembly: FeatureVideo("OrchardCore.Templates", "Templates: Override Shapes From the Admin With Liquid", "https://www.youtube.com/watch?v=uowzQ9XOtwA")]
[assembly: FeatureVideo("OrchardCore.AdminTemplates", "Admin Templates: Customize Admin Screens With Liquid", "https://www.youtube.com/watch?v=_HoBVym4lBo")]
