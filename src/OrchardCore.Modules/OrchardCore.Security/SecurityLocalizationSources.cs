using OrchardCore.Localization;

namespace OrchardCore.Security;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Security.SecurityLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class SecurityLocalizationSources
{
    /// <summary>The "Content Security Policy" tab name.</summary>
    public static readonly LocalizationSource ContentSecurityPolicy = LocalizationSource.Create("Content Security Policy", typeof(SecurityLocalizationSources),
        note: "Tab name.");

    /// <summary>The "Directives" card name.</summary>
    public static readonly LocalizationSource Directives = LocalizationSource.Create("Directives", typeof(SecurityLocalizationSources),
        note: "Card name.");

    /// <summary>The "Permissions Policy" tab name.</summary>
    public static readonly LocalizationSource PermissionsPolicy = LocalizationSource.Create("Permissions Policy", typeof(SecurityLocalizationSources),
        note: "Tab name.");

    /// <summary>The "Features" card name.</summary>
    public static readonly LocalizationSource Features = LocalizationSource.Create("Features", typeof(SecurityLocalizationSources),
        note: "Card name.");

    /// <summary>The "Referrer Policy" tab name.</summary>
    public static readonly LocalizationSource ReferrerPolicy = LocalizationSource.Create("Referrer Policy", typeof(SecurityLocalizationSources),
        note: "Tab name.");

    /// <summary>The "Policy" card name.</summary>
    public static readonly LocalizationSource Policy = LocalizationSource.Create("Policy", typeof(SecurityLocalizationSources),
        note: "Card name.");
}
