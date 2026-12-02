using OrchardCore.Email;
using OrchardCore.Email.Smtp;
using OrchardCore.Integrations;
using OrchardCore.Modules.Manifest;

[assembly: Module(
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: IntegrationProvider(
    Id = SmtpIntegrationConstants.ProviderName,
    Name = "SMTP",
    Description = "Sends email through an SMTP server, or saves it as files in a pickup directory.",
    IntegrationTypes = [EmailConstants.IntegrationType],
    Icon = "fa-solid fa-server",
    Category = "Communication",
    Dependencies =
    [
        EmailConstants.FeatureId,
        IntegrationConstants.FeatureId,
    ]
)]
