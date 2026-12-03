using OrchardCore.Integrations;
using OrchardCore.Modules.Manifest;
using OrchardCore.Sms;

[assembly: Module(
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/settings/sms/",
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Name = "SMS",
    Id = SmsConstants.FeatureId,
    Description = "Sends SMS messages through the SMS integrations added from Tools > Integrations, such as Twilio or Azure Communication Services.",
    Category = "Communication",
    Dependencies =
    [
        IntegrationConstants.FeatureId,
    ]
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
        SmsConstants.FeatureId,
    ]
)]

// The editor of the Twilio integration is available as soon as SMS integrations can be configured, while the Twilio
// provider is only enabled once a Twilio integration is saved.
[assembly: Feature(
    Id = TwilioConstants.UIFeatureId,
    Name = "Twilio Integration UI",
    Description = "Lets you configure the Twilio integration from Tools > Integrations.",
    Category = "Communication",
    EnabledWithDependencies = true,
    Dependencies =
    [
        IntegrationConstants.FeatureId,
        SmsConstants.FeatureId,
    ]
)]

[assembly: IntegrationProvider(
    Id = TwilioConstants.ProviderName,
    Name = "Twilio",
    Description = "Sends SMS messages through a Twilio account.",
    IntegrationTypes = [SmsConstants.IntegrationType],
    Icon = "fa-solid fa-comment-sms",
    Category = "Communication",
    Dependencies =
    [
        SmsConstants.FeatureId,
        IntegrationConstants.FeatureId,
        TwilioConstants.UIFeatureId,
    ]
)]
