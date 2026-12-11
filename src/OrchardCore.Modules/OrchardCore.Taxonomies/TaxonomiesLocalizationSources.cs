using OrchardCore.Localization;

namespace OrchardCore.Taxonomies;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Taxonomies.TaxonomiesLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class TaxonomiesLocalizationSources
{
    /// <summary>The "Taxonomies" card name.</summary>
    public static readonly LocalizationSource Taxonomies = LocalizationSource.Create("Taxonomies", typeof(TaxonomiesLocalizationSources),
        note: "Card name.");
}
