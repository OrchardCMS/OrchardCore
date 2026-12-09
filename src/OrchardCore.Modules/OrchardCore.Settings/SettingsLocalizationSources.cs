using OrchardCore.Localization;

namespace OrchardCore.Settings;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Settings.SettingsLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class SettingsLocalizationSources
{
    /// <summary>Gets the "Site Settings" text.</summary>
    public static readonly LocalizationSource SiteSettings = LocalizationSource.Create("Site Settings", typeof(SettingsLocalizationSources));

    /// <summary>The "Site settings" card name.</summary>
    public static readonly LocalizationSource SiteSettingsCard = LocalizationSource.Create("Site settings", typeof(SettingsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Shapes" card name.</summary>
    public static readonly LocalizationSource Shapes = LocalizationSource.Create("Shapes", typeof(SettingsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Site" tab name.</summary>
    public static readonly LocalizationSource Site = LocalizationSource.Create("Site", typeof(SettingsLocalizationSources),
        note: "Tab name.");

    /// <summary>The "Regional settings" card name.</summary>
    public static readonly LocalizationSource RegionalSettings = LocalizationSource.Create("Regional settings", typeof(SettingsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Pagination" card name.</summary>
    public static readonly LocalizationSource Pagination = LocalizationSource.Create("Pagination", typeof(SettingsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Resources" tab name.</summary>
    public static readonly LocalizationSource Resources = LocalizationSource.Create("Resources", typeof(SettingsLocalizationSources),
        note: "Tab name.");

    /// <summary>The "Scripts and stylesheets" card name.</summary>
    public static readonly LocalizationSource ScriptsAndStylesheets = LocalizationSource.Create("Scripts and stylesheets", typeof(SettingsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Cache" tab name.</summary>
    public static readonly LocalizationSource Cache = LocalizationSource.Create("Cache", typeof(SettingsLocalizationSources),
        note: "Tab name.");

    /// <summary>The "Dynamic cache" card name.</summary>
    public static readonly LocalizationSource DynamicCache = LocalizationSource.Create("Dynamic cache", typeof(SettingsLocalizationSources),
        note: "Card name.");
}
