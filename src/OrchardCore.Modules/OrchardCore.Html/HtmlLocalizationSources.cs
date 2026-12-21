using OrchardCore.Localization;

namespace OrchardCore.Html;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Html.HtmlLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class HtmlLocalizationSources
{
    /// <summary>The "Editor" card name.</summary>
    public static readonly LocalizationSource Editor = LocalizationSource.Create("Editor", typeof(HtmlLocalizationSources),
        note: "Card name.");

    /// <summary>The "Pasted images" card name.</summary>
    public static readonly LocalizationSource PastedImages = LocalizationSource.Create("Pasted images", typeof(HtmlLocalizationSources),
        note: "Card name.");
}
