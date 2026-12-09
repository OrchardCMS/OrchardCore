using OrchardCore.Localization;

namespace OrchardCore.Shortcodes;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Shortcodes.ShortcodesLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class ShortcodesLocalizationSources
{
    /// <summary>The "Shortcode templates" card name.</summary>
    public static readonly LocalizationSource ShortcodeTemplates = LocalizationSource.Create("Shortcode templates", typeof(ShortcodesLocalizationSources),
        note: "Card name.");

    /// <summary>The "Template" card name.</summary>
    public static readonly LocalizationSource Template = LocalizationSource.Create("Template", typeof(ShortcodesLocalizationSources),
        note: "Card name.");
}
