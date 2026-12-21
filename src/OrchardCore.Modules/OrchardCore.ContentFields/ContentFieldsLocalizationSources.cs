using OrchardCore.Localization;

namespace OrchardCore.ContentFields;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.ContentFields.ContentFieldsLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class ContentFieldsLocalizationSources
{
    /// <summary>The "Editor" card name.</summary>
    public static readonly LocalizationSource Editor = LocalizationSource.Create("Editor", typeof(ContentFieldsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Display mode" card name.</summary>
    public static readonly LocalizationSource DisplayMode = LocalizationSource.Create("Display mode", typeof(ContentFieldsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Pasted images" card name.</summary>
    public static readonly LocalizationSource PastedImages = LocalizationSource.Create("Pasted images", typeof(ContentFieldsLocalizationSources),
        note: "Card name.");
}
