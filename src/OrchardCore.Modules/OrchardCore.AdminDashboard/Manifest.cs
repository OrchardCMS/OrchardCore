using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Admin Dashboard",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "Allows to organize widgets in an Admin Dashboard.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/design/dashboard/",
    Dependencies =
    [
        "OrchardCore.Admin",
        "OrchardCore.Dashboards",
    ],
    Category = "Content Management"
)]
