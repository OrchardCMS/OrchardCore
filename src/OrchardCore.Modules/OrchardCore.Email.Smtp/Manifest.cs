using OrchardCore.Email;
using OrchardCore.Email.Smtp;
using OrchardCore.Integrations;
using OrchardCore.Modules.Manifest;

[assembly: Module(
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "Provides an email service provider leveraging Simple Mail Transfer Protocol (SMTP).",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/settings/email/"
)]

// The editor of the SMTP integrations is available as soon as email integrations can be configured, while the SMTP
// provider is only enabled once an SMTP integration is saved.
[assembly: Feature(
    Id = SmtpIntegrationConstants.UIFeatureId,
    Name = "SMTP Integration UI",
    Description = "Lets you configure SMTP integrations from Tools > Integrations.",
    Category = "Communication",
    EnabledWithDependencies = true,
    Dependencies =
    [
        IntegrationConstants.FeatureId,
        EmailConstants.FeatureId,
    ]
)]

[assembly: IntegrationProvider(
    Id = SmtpIntegrationConstants.ProviderName,
    Name = "SMTP",
    Description = "Sends email through an SMTP server, or saves it as files in a pickup directory.",
    IntegrationTypes = [EmailConstants.IntegrationType],
    Icon = "fa-solid fa-server",
    Category = "Communication",
    AllowMultipleInstances = true,
    Dependencies =
    [
        EmailConstants.FeatureId,
        IntegrationConstants.FeatureId,
        SmtpIntegrationConstants.UIFeatureId,
    ]
)]
