using OrchardCore.Localization;

namespace OrchardCore.Markdown;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Markdown.MarkdownLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class MarkdownLocalizationSources
{
    /// <summary>The "Editor" card name.</summary>
    public static readonly LocalizationSource Editor = LocalizationSource.Create("Editor", typeof(MarkdownLocalizationSources),
        note: "Card name.");

    /// <summary>The "Pasted images" card name.</summary>
    public static readonly LocalizationSource PastedImages = LocalizationSource.Create("Pasted images", typeof(MarkdownLocalizationSources),
        note: "Card name.");
}
