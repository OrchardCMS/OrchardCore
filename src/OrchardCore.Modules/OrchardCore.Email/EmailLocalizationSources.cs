using OrchardCore.Localization;

namespace OrchardCore.Email;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Email.EmailLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class EmailLocalizationSources
{
    /// <summary>The "Provider" card name.</summary>
    public static readonly LocalizationSource Provider = LocalizationSource.Create("Provider", typeof(EmailLocalizationSources),
        note: "Card name.");

    /// <summary>The "Addresses" card name.</summary>
    public static readonly LocalizationSource Addresses = LocalizationSource.Create("Addresses", typeof(EmailLocalizationSources),
        note: "Card name.");

    /// <summary>The "Message" card name.</summary>
    public static readonly LocalizationSource Message = LocalizationSource.Create("Message", typeof(EmailLocalizationSources),
        note: "Card name.");
}
