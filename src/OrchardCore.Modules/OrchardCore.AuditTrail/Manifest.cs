using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Audit Trail",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Category = "Security"
)]

[assembly: Feature(
    Id = "OrchardCore.AuditTrail",
    Name = "Audit Trail",
    Description = "Provides a log for recording and viewing back-end changes.",
    Category = "Security"
)]

[assembly: FeatureVideo("OrchardCore.AuditTrail", "Audit Trail: See Who Changed What and When", "https://www.youtube.com/watch?v=oQmcZt6AfPo")]
[assembly: FeatureVideo("OrchardCore.AuditTrail", "Audit Trail: Compare and Restore Content Versions", "https://www.youtube.com/watch?v=KI6OK55KCH8")]
[assembly: FeatureVideo("OrchardCore.AuditTrail", "Audit Trail Settings: Events, Retention and User Events", "https://www.youtube.com/watch?v=USRg14mPtHI")]
