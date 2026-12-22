using OrchardCore.Integrations;
using OrchardCore.Modules.Manifest;
using OrchardCore.Sms;
using OrchardCore.Sms.Azure;

[assembly: Module(
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/settings/sms/",
    Version = ManifestConstants.OrchardCoreVersion
)]

// The editor of the integrations is available as soon as SMS integrations can be configured, while the provider is
// only enabled once an integration is saved.
[assembly: Feature(
    Id = AzureSmsConstants.UIFeatureId,
    Name = "Azure Communication Services SMS Integration UI",
    Description = "Lets you configure the Azure Communication Services SMS integration from Tools > Integrations.",
    Category = "Communication",
    EnabledWithDependencies = true,
    Dependencies =
    [
        IntegrationConstants.FeatureId,
        SmsConstants.FeatureId,
    ]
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
        AzureSmsConstants.UIFeatureId,
    ]
)]
