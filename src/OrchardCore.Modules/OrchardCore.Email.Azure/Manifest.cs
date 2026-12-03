using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Azure Communication Services Email",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "Provides email service providers leveraging Azure Communication Services (ACS).",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/settings/email/",
    Dependencies =
    [
        "OrchardCore.Email",
    ],
    Category = "Communication"
)]
