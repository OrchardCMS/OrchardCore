using OrchardCore.Localization;

namespace OrchardCore.Indexing;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Indexing.IndexingLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class IndexingLocalizationSources
{
    /// <summary>The "Index profiles" card name.</summary>
    public static readonly LocalizationSource IndexProfiles = LocalizationSource.Create("Index profiles", typeof(IndexingLocalizationSources),
        note: "Card name.");

    /// <summary>The "Indexes" card name.</summary>
    public static readonly LocalizationSource Indexes = LocalizationSource.Create("Indexes", typeof(IndexingLocalizationSources),
        note: "Card name.");

    /// <summary>The "Indexed content" card name.</summary>
    public static readonly LocalizationSource IndexedContent = LocalizationSource.Create("Indexed content", typeof(IndexingLocalizationSources),
        note: "Card name.");
}
