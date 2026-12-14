using OrchardCore.Localization;

namespace OrchardCore.Sms;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Sms.SmsLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class SmsLocalizationSources
{
    /// <summary>The "Message" card name.</summary>
    public static readonly LocalizationSource Message = LocalizationSource.Create("Message", typeof(SmsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Twilio account" card name.</summary>
    public static readonly LocalizationSource TwilioAccount = LocalizationSource.Create("Twilio account", typeof(SmsLocalizationSources),
        note: "Card name.");
}
