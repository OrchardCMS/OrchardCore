using OrchardCore.Localization;

namespace OrchardCore.Admin;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Admin.AdminLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class AdminLocalizationSources
{
    /// <summary>The "Appearance" card name.</summary>
    public static readonly LocalizationSource Appearance = LocalizationSource.Create("Appearance", typeof(AdminLocalizationSources),
        note: "Card name.");

    /// <summary>The "Navigation" card name.</summary>
    public static readonly LocalizationSource Navigation = LocalizationSource.Create("Navigation", typeof(AdminLocalizationSources),
        note: "Card name.");

    /// <summary>The "Lists" card name.</summary>
    public static readonly LocalizationSource Lists = LocalizationSource.Create("Lists", typeof(AdminLocalizationSources),
        note: "Card name.");
}
