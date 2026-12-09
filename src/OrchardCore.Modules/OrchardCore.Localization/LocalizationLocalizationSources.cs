using OrchardCore.Localization;

namespace OrchardCore.Localization;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Localization.LocalizationLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class LocalizationLocalizationSources
{
    /// <summary>The "Cultures" card name.</summary>
    public static readonly LocalizationSource Cultures = LocalizationSource.Create("Cultures", typeof(LocalizationLocalizationSources),
        note: "Card name.");
}
