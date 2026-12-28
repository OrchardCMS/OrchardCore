using OrchardCore.Localization;

namespace OrchardCore.Roles;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Roles.RolesLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class RolesLocalizationSources
{
    /// <summary>The "Permissions" card name.</summary>
    public static readonly LocalizationSource Permissions = LocalizationSource.Create("Permissions", typeof(RolesLocalizationSources),
        note: "Card name.");
}
