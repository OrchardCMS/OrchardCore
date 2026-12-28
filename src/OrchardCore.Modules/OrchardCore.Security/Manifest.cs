using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Security",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The Security module adds HTTP headers to follow security best practices.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/settings/security/",
    Category = "Security"
)]
