using OrchardCore.Localization;

namespace OrchardCore.Contents;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Contents.ContentsLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class ContentsLocalizationSources
{
    /// <summary>Gets the "All content" text.</summary>
    public static readonly LocalizationSource AllContent = LocalizationSource.Create("All content", typeof(ContentsLocalizationSources));

    /// <summary>Gets the title of the content version pruning job.</summary>
    public static readonly LocalizationSource ContentVersionPruningJobTitle = LocalizationSource.Create("Content version pruning", typeof(ContentsLocalizationSources));

    /// <summary>Gets the description of the content version pruning job.</summary>
    public static readonly LocalizationSource ContentVersionPruningJobDescription = LocalizationSource.Create("Deletes the old versions of content items that are neither the latest nor the published one.", typeof(ContentsLocalizationSources));

    /// <summary>Gets the "Export content to deployment target" text.</summary>
    public static readonly LocalizationSource ExportContentToDeploymentTarget = LocalizationSource.Create("Export content to deployment target", typeof(ContentsLocalizationSources));

    /// <summary>The "Content item info" card name.</summary>
    public static readonly LocalizationSource ContentItemInfo = LocalizationSource.Create("Content item info", typeof(ContentsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Content" tab name.</summary>
    public static readonly LocalizationSource Content = LocalizationSource.Create("Content", typeof(ContentsLocalizationSources),
        note: "Tab name.");

    /// <summary>The "Export" card name.</summary>
    public static readonly LocalizationSource Export = LocalizationSource.Create("Export", typeof(ContentsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Deployment plan" card name.</summary>
    public static readonly LocalizationSource DeploymentPlan = LocalizationSource.Create("Deployment plan", typeof(ContentsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Quick navigation" card name.</summary>
    public static readonly LocalizationSource QuickNavigation = LocalizationSource.Create("Quick navigation", typeof(ContentsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Full-text search" card name.</summary>
    public static readonly LocalizationSource FullTextSearch = LocalizationSource.Create("Full-text search", typeof(ContentsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Pruning" card name.</summary>
    public static readonly LocalizationSource Pruning = LocalizationSource.Create("Pruning", typeof(ContentsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Diff" tab name, of the changes of a content item in the details of an audit trail event.</summary>
    public static readonly LocalizationSource Diff = LocalizationSource.Create("Diff", typeof(ContentsLocalizationSources),
        note: "Tab name, of the changes of a content item in the details of an audit trail event.");
}
