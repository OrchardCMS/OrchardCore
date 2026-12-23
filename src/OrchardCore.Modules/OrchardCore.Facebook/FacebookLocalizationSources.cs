using OrchardCore.Localization;

namespace OrchardCore.Facebook;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Facebook.FacebookLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class FacebookLocalizationSources
{
    /// <summary>Gets the "Meta" text.</summary>
    public static readonly LocalizationSource Meta = LocalizationSource.Create("Meta", typeof(FacebookLocalizationSources));

    /// <summary>The "Pixel" card name.</summary>
    public static readonly LocalizationSource Pixel = LocalizationSource.Create("Pixel", typeof(FacebookLocalizationSources),
        note: "Card name.");

    /// <summary>The "Conversions API" card name.</summary>
    public static readonly LocalizationSource ConversionsApi = LocalizationSource.Create("Conversions API", typeof(FacebookLocalizationSources),
        note: "Card name.");

    /// <summary>The "Application" card name.</summary>
    public static readonly LocalizationSource Application = LocalizationSource.Create("Application", typeof(FacebookLocalizationSources),
        note: "Card name.");

    /// <summary>The "JavaScript SDK" card name.</summary>
    public static readonly LocalizationSource JavaScriptSdk = LocalizationSource.Create("JavaScript SDK", typeof(FacebookLocalizationSources),
        note: "Card name.");

    /// <summary>The "Login" card name.</summary>
    public static readonly LocalizationSource Login = LocalizationSource.Create("Login", typeof(FacebookLocalizationSources),
        note: "Card name.");
}
