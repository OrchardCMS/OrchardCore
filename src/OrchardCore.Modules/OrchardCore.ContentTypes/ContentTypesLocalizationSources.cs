using OrchardCore.Localization;

namespace OrchardCore.ContentTypes;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.ContentTypes.ContentTypesLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class ContentTypesLocalizationSources
{
    /// <summary>Gets the "Replace content definitions" text.</summary>
    public static readonly LocalizationSource ReplaceContentDefinitions = LocalizationSource.Create("Replace content definitions", typeof(ContentTypesLocalizationSources));

    /// <summary>Gets the "Update content definitions" text.</summary>
    public static readonly LocalizationSource UpdateContentDefinitions = LocalizationSource.Create("Update content definitions", typeof(ContentTypesLocalizationSources));

    /// <summary>The "Content definitions" card name.</summary>
    public static readonly LocalizationSource ContentDefinitions = LocalizationSource.Create("Content definitions", typeof(ContentTypesLocalizationSources),
        note: "Card name.");

    /// <summary>The "Parts" card name.</summary>
    public static readonly LocalizationSource Parts = LocalizationSource.Create("Parts", typeof(ContentTypesLocalizationSources),
        note: "Card name.");

    /// <summary>The "Fields" card name.</summary>
    public static readonly LocalizationSource Fields = LocalizationSource.Create("Fields", typeof(ContentTypesLocalizationSources),
        note: "Card name.");

    /// <summary>The "Behavior" card name.</summary>
    public static readonly LocalizationSource Behavior = LocalizationSource.Create("Behavior", typeof(ContentTypesLocalizationSources),
        note: "Card name.");

    /// <summary>The "GraphQL" card name.</summary>
    public static readonly LocalizationSource GraphQL = LocalizationSource.Create("GraphQL", typeof(ContentTypesLocalizationSources),
        note: "Card name.");
}
