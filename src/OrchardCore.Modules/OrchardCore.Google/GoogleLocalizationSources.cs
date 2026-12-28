using OrchardCore.Localization;

namespace OrchardCore.Google;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Google.GoogleLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class GoogleLocalizationSources
{
    /// <summary>The "Tracking" card name.</summary>
    public static readonly LocalizationSource Tracking = LocalizationSource.Create("Tracking", typeof(GoogleLocalizationSources),
        note: "Card name.");

    /// <summary>The "Application" card name.</summary>
    public static readonly LocalizationSource Application = LocalizationSource.Create("Application", typeof(GoogleLocalizationSources),
        note: "Card name.");

    /// <summary>The "Container" card name.</summary>
    public static readonly LocalizationSource Container = LocalizationSource.Create("Container", typeof(GoogleLocalizationSources),
        note: "Card name.");
}
