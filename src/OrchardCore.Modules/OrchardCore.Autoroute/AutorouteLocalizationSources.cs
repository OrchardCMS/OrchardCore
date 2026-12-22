using OrchardCore.Localization;

namespace OrchardCore.Autoroute;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Autoroute.AutorouteLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class AutorouteLocalizationSources
{
    /// <summary>The "Contained items" card name.</summary>
    public static readonly LocalizationSource ContainedItems = LocalizationSource.Create("Contained items", typeof(AutorouteLocalizationSources),
        note: "Card name.");
}
