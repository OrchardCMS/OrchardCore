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
    /// <summary>The "Providers" tab name.</summary>
    public static readonly LocalizationSource Providers = LocalizationSource.Create("Providers", typeof(SmsLocalizationSources),
        note: "Tab name.");

    /// <summary>The "Default provider" card name.</summary>
    public static readonly LocalizationSource DefaultProvider = LocalizationSource.Create("Default provider", typeof(SmsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Message" card name.</summary>
    public static readonly LocalizationSource Message = LocalizationSource.Create("Message", typeof(SmsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Twilio" tab name.</summary>
    public static readonly LocalizationSource Twilio = LocalizationSource.Create("Twilio", typeof(SmsLocalizationSources),
        note: "Tab name.");

    /// <summary>The "Twilio provider" card name.</summary>
    public static readonly LocalizationSource TwilioProvider = LocalizationSource.Create("Twilio provider", typeof(SmsLocalizationSources),
        note: "Card name.");
}
