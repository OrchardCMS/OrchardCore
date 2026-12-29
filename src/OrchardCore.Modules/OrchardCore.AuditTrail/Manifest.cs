using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Audit Trail",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/content/audit-trail/",
    Version = ManifestConstants.OrchardCoreVersion,
    Category = "Security"
)]

[assembly: Feature(
    Id = "OrchardCore.AuditTrail",
    Name = "Audit Trail",
    Description = "Provides a log for recording and viewing back-end changes.",
    Dependencies = ["OrchardCore.Jobs"],
    Category = "Security"
)]
