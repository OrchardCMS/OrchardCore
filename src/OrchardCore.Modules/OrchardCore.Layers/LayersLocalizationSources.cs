using OrchardCore.Localization;

namespace OrchardCore.Layers;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Layers.LayersLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class LayersLocalizationSources
{
    /// <summary>The "Layers" card name.</summary>
    public static readonly LocalizationSource Layers = LocalizationSource.Create("Layers", typeof(LayersLocalizationSources),
        note: "Card name.");

    /// <summary>The "Rules" card name.</summary>
    public static readonly LocalizationSource Rules = LocalizationSource.Create("Rules", typeof(LayersLocalizationSources),
        note: "Card name.");

    /// <summary>The "Zones" card name.</summary>
    public static readonly LocalizationSource Zones = LocalizationSource.Create("Zones", typeof(LayersLocalizationSources),
        note: "Card name.");
}
