using OrchardCore.Integrations;
using OrchardCore.Modules.Manifest;
using OrchardCore.Sms;
using OrchardCore.Sms.Azure;

[assembly: Module(
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: IntegrationProvider(
    Id = AzureSmsConstants.ProviderName,
    Name = "Azure Communication Services SMS",
    Description = "Sends SMS messages through Azure Communication Services (ACS).",
    IntegrationTypes = [SmsConstants.IntegrationType],
    Icon = "fa-brands fa-microsoft",
    Category = "Communication",
    Dependencies =
    [
        SmsConstants.FeatureId,
        IntegrationConstants.FeatureId,
    ]
)]
