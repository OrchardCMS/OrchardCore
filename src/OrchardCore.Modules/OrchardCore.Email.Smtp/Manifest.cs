using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "SMTP Email Provider",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "Provides an email service provider leveraging Simple Mail Transfer Protocol (SMTP).",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/settings/email/",
    Dependencies =
    [
        "OrchardCore.Email",
    ],
    Category = "Communication"
)]
