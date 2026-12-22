using OrchardCore.Localization;

namespace OrchardCore.Seo;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Seo.SeoLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class SeoLocalizationSources
{
    /// <summary>The "Rules" card name.</summary>
    public static readonly LocalizationSource Rules = LocalizationSource.Create("Rules", typeof(SeoLocalizationSources),
        note: "Card name.");

    /// <summary>The "Preview" card name, of the generated robots.txt file.</summary>
    public static readonly LocalizationSource Preview = LocalizationSource.Create("Preview", typeof(SeoLocalizationSources),
        note: "Card name, of the preview of the robots.txt file that the site serves.");

    /// <summary>The "Open Graph" card name.</summary>
    public static readonly LocalizationSource OpenGraph = LocalizationSource.Create("Open Graph", typeof(SeoLocalizationSources),
        note: "Card name, of the Open Graph protocol meta tags.");

    /// <summary>The "Twitter" card name.</summary>
    public static readonly LocalizationSource Twitter = LocalizationSource.Create("Twitter", typeof(SeoLocalizationSources),
        note: "Card name, of the Twitter card meta tags.");

    /// <summary>The "Google schema" card name.</summary>
    public static readonly LocalizationSource GoogleSchema = LocalizationSource.Create("Google schema", typeof(SeoLocalizationSources),
        note: "Card name, of the structured data for Google.");
}
