using OrchardCore.Localization;

namespace OrchardCore.Indexing.Core;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Indexing.Core.IndexingLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class IndexingLocalizationSources
{
    /// <summary>Gets the "Index profiles" text.</summary>
    public static readonly LocalizationSource IndexProfiles = LocalizationSource.Create("Index profiles", typeof(IndexingLocalizationSources));

    /// <summary>Gets the "Indexing" text.</summary>
    public static readonly LocalizationSource Indexing = LocalizationSource.Create("Indexing", typeof(IndexingLocalizationSources));

    /// <summary>Gets the "Rebuild indexes" text.</summary>
    public static readonly LocalizationSource RebuildIndexes = LocalizationSource.Create("Rebuild indexes", typeof(IndexingLocalizationSources));

    /// <summary>Gets the "Reset indexes" text.</summary>
    public static readonly LocalizationSource ResetIndexes = LocalizationSource.Create("Reset indexes", typeof(IndexingLocalizationSources));
}
