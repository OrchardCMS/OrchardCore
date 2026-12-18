using OrchardCore.Localization;

namespace OrchardCore.GitHub;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.GitHub.GitHubLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class GitHubLocalizationSources
{
    /// <summary>The "Application" card name.</summary>
    public static readonly LocalizationSource Application = LocalizationSource.Create("Application", typeof(GitHubLocalizationSources),
        note: "Card name.");
}
