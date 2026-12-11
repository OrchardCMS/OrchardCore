using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Email",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "Provides the necessary infrastructure for configuring email settings.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/settings/email/",
    Category = "Communication",
    Dependencies = new[] { "OrchardCore.Settings" }
)]
