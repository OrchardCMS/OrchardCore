using OrchardCore.Localization;

namespace OrchardCore.Placements;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Placements.PlacementsLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class PlacementsLocalizationSources
{
    /// <summary>The "Placements" card name.</summary>
    public static readonly LocalizationSource Placements = LocalizationSource.Create("Placements", typeof(PlacementsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Placement" card name.</summary>
    public static readonly LocalizationSource Placement = LocalizationSource.Create("Placement", typeof(PlacementsLocalizationSources),
        note: "Card name.");
}
