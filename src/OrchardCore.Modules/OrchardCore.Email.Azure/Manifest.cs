using OrchardCore.Email;
using OrchardCore.Email.Azure;
using OrchardCore.Integrations;
using OrchardCore.Modules.Manifest;

[assembly: Module(
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "Provides email service providers leveraging Azure Communication Services (ACS).",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/settings/email/"
)]

// The editor of the integrations is available as soon as email integrations can be configured, while the provider is
// only enabled once an integration is saved.
[assembly: Feature(
    Id = AzureEmailConstants.UIFeatureId,
    Name = "Azure Communication Services Email Integration UI",
    Description = "Lets you configure the Azure Communication Services email integration from Tools > Integrations.",
    Category = "Communication",
    EnabledWithDependencies = true,
    Dependencies =
    [
        IntegrationConstants.FeatureId,
        EmailConstants.FeatureId,
    ]
)]

[assembly: IntegrationProvider(
    Id = AzureEmailConstants.ProviderName,
    Name = "Azure Communication Services Email",
    Description = "Sends email through Azure Communication Services (ACS).",
    IntegrationTypes = [EmailConstants.IntegrationType],
    Icon = "fa-brands fa-microsoft",
    Category = "Communication",
    Dependencies =
    [
        EmailConstants.FeatureId,
        IntegrationConstants.FeatureId,
        AzureEmailConstants.UIFeatureId,
    ]
)]
