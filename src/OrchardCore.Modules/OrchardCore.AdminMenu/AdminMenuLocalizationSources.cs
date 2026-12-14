using OrchardCore.Localization;

namespace OrchardCore.AdminMenu;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.AdminMenu.AdminMenuLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class AdminMenuLocalizationSources
{
    /// <summary>Gets the "Admin Menus" text.</summary>
    public static readonly LocalizationSource AdminMenus = LocalizationSource.Create("Admin Menus", typeof(AdminMenuLocalizationSources));

    /// <summary>The "Link" card name.</summary>
    public static readonly LocalizationSource Link = LocalizationSource.Create("Link", typeof(AdminMenuLocalizationSources),
        note: "Card name.");

    /// <summary>The "Placeholder" card name.</summary>
    public static readonly LocalizationSource Placeholder = LocalizationSource.Create("Placeholder", typeof(AdminMenuLocalizationSources),
        note: "Card name.");

    /// <summary>The "Admin menus" card name.</summary>
    public static readonly LocalizationSource AdminMenusCard = LocalizationSource.Create("Admin menus", typeof(AdminMenuLocalizationSources),
        note: "Card name.");

    /// <summary>The "Position" card name.</summary>
    public static readonly LocalizationSource Position = LocalizationSource.Create("Position", typeof(AdminMenuLocalizationSources),
        note: "Card name.");
}
