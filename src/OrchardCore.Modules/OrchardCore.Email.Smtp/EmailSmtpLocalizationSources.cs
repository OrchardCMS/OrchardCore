using OrchardCore.Localization;

namespace OrchardCore.Email.Smtp;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Email.Smtp.EmailSmtpLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class EmailSmtpLocalizationSources
{
    /// <summary>The "Sender" card name.</summary>
    public static readonly LocalizationSource Sender = LocalizationSource.Create("Sender", typeof(EmailSmtpLocalizationSources),
        note: "Card name.");

    /// <summary>The "Network delivery" card name.</summary>
    public static readonly LocalizationSource NetworkDelivery = LocalizationSource.Create("Network delivery", typeof(EmailSmtpLocalizationSources),
        note: "Card name.");

    /// <summary>The "Pickup directory" card name.</summary>
    public static readonly LocalizationSource PickupDirectory = LocalizationSource.Create("Pickup directory", typeof(EmailSmtpLocalizationSources),
        note: "Card name.");
}
