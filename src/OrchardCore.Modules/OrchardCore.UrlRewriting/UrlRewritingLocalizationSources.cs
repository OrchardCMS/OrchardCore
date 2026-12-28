using OrchardCore.Localization;

namespace OrchardCore.UrlRewriting;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.UrlRewriting.UrlRewritingLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class UrlRewritingLocalizationSources
{
    /// <summary>The "Redirect" card name.</summary>
    public static readonly LocalizationSource Redirect = LocalizationSource.Create("Redirect", typeof(UrlRewritingLocalizationSources),
        note: "Card name.");

    /// <summary>The "Rewrite" card name.</summary>
    public static readonly LocalizationSource Rewrite = LocalizationSource.Create("Rewrite", typeof(UrlRewritingLocalizationSources),
        note: "Card name.");
}
