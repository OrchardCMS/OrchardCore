using OrchardCore.Localization;

namespace OrchardCore.Elasticsearch.Core;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Elasticsearch.Core.ElasticsearchLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class ElasticsearchLocalizationSources
{
    /// <summary>Gets the "Elasticsearch Search Indexes" text.</summary>
    public static readonly LocalizationSource ElasticsearchSearchIndexes = LocalizationSource.Create("Elasticsearch Search Indexes", typeof(ElasticsearchLocalizationSources));

    /// <summary>Gets the "Rebuild Elasticsearch Indices" text.</summary>
    public static readonly LocalizationSource RebuildElasticsearchIndices = LocalizationSource.Create("Rebuild Elasticsearch Indices", typeof(ElasticsearchLocalizationSources));

    /// <summary>Gets the "Reset Elasticsearch Indices" text.</summary>
    public static readonly LocalizationSource ResetElasticsearchIndices = LocalizationSource.Create("Reset Elasticsearch Indices", typeof(ElasticsearchLocalizationSources));

    /// <summary>The "Indexing" card name.</summary>
    public static readonly LocalizationSource Indexing = LocalizationSource.Create("Indexing", typeof(ElasticsearchLocalizationSources),
        note: "Card name.");

    /// <summary>The "Editor" card name.</summary>
    public static readonly LocalizationSource Editor = LocalizationSource.Create("Editor", typeof(ElasticsearchLocalizationSources),
        note: "Card name.");

    /// <summary>The "Indexes" card name.</summary>
    public static readonly LocalizationSource Indexes = LocalizationSource.Create("Indexes", typeof(ElasticsearchLocalizationSources),
        note: "Card name.");

    /// <summary>The "Index settings" card name.</summary>
    public static readonly LocalizationSource IndexSettings = LocalizationSource.Create("Index settings", typeof(ElasticsearchLocalizationSources),
        note: "Card name.");

    /// <summary>The "Default query" card name.</summary>
    public static readonly LocalizationSource DefaultQuery = LocalizationSource.Create("Default query", typeof(ElasticsearchLocalizationSources),
        note: "Card name.");

    /// <summary>The "Query" card name.</summary>
    public static readonly LocalizationSource Query = LocalizationSource.Create("Query", typeof(ElasticsearchLocalizationSources),
        note: "Card name.");
}
