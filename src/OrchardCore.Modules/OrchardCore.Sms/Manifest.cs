using OrchardCore.Modules.Manifest;

[assembly: Module(
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/settings/sms/",
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Name = "SMS",
    Id = "OrchardCore.Sms",
    Description = "Provides settings and services to send SMS messages.",
    Category = "Communication"
)]

[assembly: Feature(
    Name = "SMS Notifications",
    Id = "OrchardCore.Notifications.Sms",
    Description = "Provides a way to send SMS notifications to users.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/forms-and-automation/notifications/",
    Category = "Notifications",
    Dependencies =
    [
        "OrchardCore.Notifications",
        "OrchardCore.Sms",
    ]
)]
