using OrchardCore.Localization;

namespace OrchardCore.Users;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Users.UsersLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class UsersLocalizationSources
{
    /// <summary>Gets the "Custom User Settings" text.</summary>
    public static readonly LocalizationSource CustomUserSettings = LocalizationSource.Create("Custom User Settings", typeof(UsersLocalizationSources));

    /// <summary>The "Name" sort option shown next to "Email" in the users list. Sorts by account username.</summary>
    public static readonly LocalizationSource UserNameSort = LocalizationSource.Create("Name", typeof(UsersLocalizationSources),
        note: "Sort option for the user's account username, not a personal name or a technical field identifier.");
}
