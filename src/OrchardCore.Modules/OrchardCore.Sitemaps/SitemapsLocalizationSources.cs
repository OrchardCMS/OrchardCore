using OrchardCore.Localization;

namespace OrchardCore.Sitemaps;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Sitemaps.SitemapsLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class SitemapsLocalizationSources
{
    /// <summary>The "Sitemaps" card name.</summary>
    public static readonly LocalizationSource Sitemaps = LocalizationSource.Create("Sitemaps", typeof(SitemapsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Custom path" card name.</summary>
    public static readonly LocalizationSource CustomPath = LocalizationSource.Create("Custom path", typeof(SitemapsLocalizationSources),
        note: "Card name.");
}
