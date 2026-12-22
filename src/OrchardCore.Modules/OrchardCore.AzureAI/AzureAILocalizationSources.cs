using OrchardCore.Localization;

namespace OrchardCore.AzureAI;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.AzureAI.AzureAILocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class AzureAILocalizationSources
{
    /// <summary>The "Connection" card name.</summary>
    public static readonly LocalizationSource Connection = LocalizationSource.Create("Connection", typeof(AzureAILocalizationSources),
        note: "Card name.");

    /// <summary>The "Indexes" card name.</summary>
    public static readonly LocalizationSource Indexes = LocalizationSource.Create("Indexes", typeof(AzureAILocalizationSources),
        note: "Card name.");

    /// <summary>The "Index settings" card name.</summary>
    public static readonly LocalizationSource IndexSettings = LocalizationSource.Create("Index settings", typeof(AzureAILocalizationSources),
        note: "Card name.");

    /// <summary>The "Default query" card name.</summary>
    public static readonly LocalizationSource DefaultQuery = LocalizationSource.Create("Default query", typeof(AzureAILocalizationSources),
        note: "Card name.");

    /// <summary>The "Indexing" card name.</summary>
    public static readonly LocalizationSource Indexing = LocalizationSource.Create("Indexing", typeof(AzureAILocalizationSources),
        note: "Card name.");
}
