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
    /// <summary>The "SMTP" tab name.</summary>
    public static readonly LocalizationSource Smtp = LocalizationSource.Create("SMTP", typeof(EmailSmtpLocalizationSources),
        note: "Tab name.");

    /// <summary>The "SMTP provider" card name.</summary>
    public static readonly LocalizationSource SmtpProvider = LocalizationSource.Create("SMTP provider", typeof(EmailSmtpLocalizationSources),
        note: "Card name.");
}
