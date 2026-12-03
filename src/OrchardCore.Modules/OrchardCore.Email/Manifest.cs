using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Email",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "Sends email through the email integrations added from Tools > Integrations, such as SMTP or Azure Communication Services.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/settings/email/",
    Category = "Communication",
    Dependencies =
    [
        "OrchardCore.Settings",
        "OrchardCore.Integrations",
    ]
)]
