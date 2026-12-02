using OrchardCore.Integrations;
using OrchardCore.Modules.Manifest;
using OrchardCore.Sms;

[assembly: Module(
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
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
    Category = "Notifications",
    Dependencies =
    [
        "OrchardCore.Notifications",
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
    ]
)]
