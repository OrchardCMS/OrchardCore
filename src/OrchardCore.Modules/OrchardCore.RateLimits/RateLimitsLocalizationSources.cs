using OrchardCore.Localization;

namespace OrchardCore.RateLimits;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.RateLimits.RateLimitsLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class RateLimitsLocalizationSources
{
    /// <summary>The "Limits" card name.</summary>
    public static readonly LocalizationSource Limits = LocalizationSource.Create("Limits", typeof(RateLimitsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Target" card name.</summary>
    public static readonly LocalizationSource Target = LocalizationSource.Create("Target", typeof(RateLimitsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Limiters" card name.</summary>
    public static readonly LocalizationSource Limiters = LocalizationSource.Create("Limiters", typeof(RateLimitsLocalizationSources),
        note: "Card name.");
}
