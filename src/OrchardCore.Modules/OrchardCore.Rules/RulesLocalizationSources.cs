using OrchardCore.Localization;

namespace OrchardCore.Rules;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Rules.RulesLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class RulesLocalizationSources
{
    /// <summary>The "All" card name.</summary>
    public static readonly LocalizationSource All = LocalizationSource.Create("All", typeof(RulesLocalizationSources),
        note: "Card name.");

    /// <summary>The "Any" card name.</summary>
    public static readonly LocalizationSource Any = LocalizationSource.Create("Any", typeof(RulesLocalizationSources),
        note: "Card name.");

    /// <summary>The "Boolean" card name.</summary>
    public static readonly LocalizationSource Boolean = LocalizationSource.Create("Boolean", typeof(RulesLocalizationSources),
        note: "Card name.");

    /// <summary>The "Content type" card name.</summary>
    public static readonly LocalizationSource ContentType = LocalizationSource.Create("Content type", typeof(RulesLocalizationSources),
        note: "Card name.");

    /// <summary>The "Culture" card name.</summary>
    public static readonly LocalizationSource Culture = LocalizationSource.Create("Culture", typeof(RulesLocalizationSources),
        note: "Card name.");

    /// <summary>The "Homepage" card name.</summary>
    public static readonly LocalizationSource Homepage = LocalizationSource.Create("Homepage", typeof(RulesLocalizationSources),
        note: "Card name.");

    /// <summary>The "Is anonymous" card name.</summary>
    public static readonly LocalizationSource IsAnonymous = LocalizationSource.Create("Is anonymous", typeof(RulesLocalizationSources),
        note: "Card name.");

    /// <summary>The "Is authenticated" card name.</summary>
    public static readonly LocalizationSource IsAuthenticated = LocalizationSource.Create("Is authenticated", typeof(RulesLocalizationSources),
        note: "Card name.");

    /// <summary>The "Javascript" card name.</summary>
    public static readonly LocalizationSource Javascript = LocalizationSource.Create("Javascript", typeof(RulesLocalizationSources),
        note: "Card name.");

    /// <summary>The "Role" card name.</summary>
    public static readonly LocalizationSource Role = LocalizationSource.Create("Role", typeof(RulesLocalizationSources),
        note: "Card name.");

    /// <summary>The "Url" card name.</summary>
    public static readonly LocalizationSource Url = LocalizationSource.Create("Url", typeof(RulesLocalizationSources),
        note: "Card name.");
}
