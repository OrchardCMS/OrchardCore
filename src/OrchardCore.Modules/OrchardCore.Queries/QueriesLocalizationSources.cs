using OrchardCore.Localization;

namespace OrchardCore.Queries;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Queries.QueriesLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class QueriesLocalizationSources
{
    /// <summary>Gets the "Queried Content Items" text.</summary>
    public static readonly LocalizationSource QueriedContentItems = LocalizationSource.Create("Queried Content Items", typeof(QueriesLocalizationSources));

    /// <summary>The "Query" card name.</summary>
    public static readonly LocalizationSource Query = LocalizationSource.Create("Query", typeof(QueriesLocalizationSources),
        note: "Card name.");

    /// <summary>The "GraphQL" card name.</summary>
    public static readonly LocalizationSource GraphQL = LocalizationSource.Create("GraphQL", typeof(QueriesLocalizationSources),
        note: "Card name.");
}
