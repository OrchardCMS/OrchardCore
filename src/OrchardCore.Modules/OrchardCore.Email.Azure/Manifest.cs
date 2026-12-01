using OrchardCore.Email;
using OrchardCore.Email.Azure;
using OrchardCore.Integrations;
using OrchardCore.Modules.Manifest;

[assembly: Module(
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: IntegrationProvider(
    Id = AzureEmailConstants.ProviderName,
    Name = "Azure Communication Services Email",
    Description = "Sends email through Azure Communication Services (ACS).",
    IntegrationType = EmailConstants.IntegrationType,
    Icon = "fa-brands fa-microsoft",
    Category = "Communication",
    Dependencies =
    [
        EmailConstants.FeatureId,
        IntegrationConstants.FeatureId,
    ]
)]
