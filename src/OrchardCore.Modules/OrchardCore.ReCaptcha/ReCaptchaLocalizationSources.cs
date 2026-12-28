using OrchardCore.Localization;

namespace OrchardCore.ReCaptcha;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.ReCaptcha.ReCaptchaLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class ReCaptchaLocalizationSources
{
    /// <summary>The "Keys" card name.</summary>
    public static readonly LocalizationSource Keys = LocalizationSource.Create("Keys", typeof(ReCaptchaLocalizationSources),
        note: "Card name.");
}
