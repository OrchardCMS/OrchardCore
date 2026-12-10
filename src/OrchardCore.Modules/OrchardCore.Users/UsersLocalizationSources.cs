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

    /// <summary>The "User Info" card name.</summary>
    public static readonly LocalizationSource UserInfo = LocalizationSource.Create("User Info", typeof(UsersLocalizationSources),
        note: "Card name.");

    /// <summary>The "Custom user settings" card name.</summary>
    public static readonly LocalizationSource CustomUserSettingsCard = LocalizationSource.Create("Custom user settings", typeof(UsersLocalizationSources),
        note: "Card name.");

    /// <summary>The "Two-Factor Authentication" tab name.</summary>
    public static readonly LocalizationSource TwoFactorAuthentication = LocalizationSource.Create("Two-Factor Authentication", typeof(UsersLocalizationSources),
        note: "Tab name.");

    /// <summary>The "Authenticator app" card name.</summary>
    public static readonly LocalizationSource AuthenticatorApp = LocalizationSource.Create("Authenticator app", typeof(UsersLocalizationSources),
        note: "Card name.");

    /// <summary>The "Email change" card name.</summary>
    public static readonly LocalizationSource EmailChange = LocalizationSource.Create("Email change", typeof(UsersLocalizationSources),
        note: "Card name.");

    /// <summary>The "Password" card name.</summary>
    public static readonly LocalizationSource Password = LocalizationSource.Create("Password", typeof(UsersLocalizationSources),
        note: "Card name.");

    /// <summary>The "Email authenticator" card name.</summary>
    public static readonly LocalizationSource EmailAuthenticator = LocalizationSource.Create("Email authenticator", typeof(UsersLocalizationSources),
        note: "Card name.");

    /// <summary>The "External Login" tab name.</summary>
    public static readonly LocalizationSource ExternalLogin = LocalizationSource.Create("External Login", typeof(UsersLocalizationSources),
        note: "Tab name.");

    /// <summary>The "Login" card name.</summary>
    public static readonly LocalizationSource Login = LocalizationSource.Create("Login", typeof(UsersLocalizationSources),
        note: "Card name.");

    /// <summary>The "User synchronization" card name.</summary>
    public static readonly LocalizationSource UserSynchronization = LocalizationSource.Create("User synchronization", typeof(UsersLocalizationSources),
        note: "Card name.");

    /// <summary>The "External Authentication" tab name.</summary>
    public static readonly LocalizationSource ExternalAuthentication = LocalizationSource.Create("External Authentication", typeof(UsersLocalizationSources),
        note: "Tab name.");

    /// <summary>The "Registration" card name.</summary>
    public static readonly LocalizationSource Registration = LocalizationSource.Create("Registration", typeof(UsersLocalizationSources),
        note: "Card name.");

    /// <summary>The "User name generation" card name.</summary>
    public static readonly LocalizationSource UserNameGeneration = LocalizationSource.Create("User name generation", typeof(UsersLocalizationSources),
        note: "Card name.");

    /// <summary>The "Account changes" card name.</summary>
    public static readonly LocalizationSource AccountChanges = LocalizationSource.Create("Account changes", typeof(UsersLocalizationSources),
        note: "Card name.");

    /// <summary>The "Password reset" card name.</summary>
    public static readonly LocalizationSource PasswordReset = LocalizationSource.Create("Password reset", typeof(UsersLocalizationSources),
        note: "Card name.");

    /// <summary>The "Roles" card name.</summary>
    public static readonly LocalizationSource Roles = LocalizationSource.Create("Roles", typeof(UsersLocalizationSources),
        note: "Card name.");

    /// <summary>The "SMS authenticator" card name.</summary>
    public static readonly LocalizationSource SmsAuthenticator = LocalizationSource.Create("SMS authenticator", typeof(UsersLocalizationSources),
        note: "Card name.");

    /// <summary>The "Account" card name.</summary>
    public static readonly LocalizationSource Account = LocalizationSource.Create("Account", typeof(UsersLocalizationSources),
        note: "Card name.");

    /// <summary>The "Security Page" tab name.</summary>
    public static readonly LocalizationSource SecurityPage = LocalizationSource.Create("Security Page", typeof(UsersLocalizationSources),
        note: "Tab name.");

    /// <summary>The "Theme" card name.</summary>
    public static readonly LocalizationSource Theme = LocalizationSource.Create("Theme", typeof(UsersLocalizationSources),
        note: "Card name.");

    /// <summary>The "Regional settings" card name.</summary>
    public static readonly LocalizationSource RegionalSettings = LocalizationSource.Create("Regional settings", typeof(UsersLocalizationSources),
        note: "Card name.");
}
