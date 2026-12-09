namespace OrchardCore.ReCaptcha;

/// <summary>
/// The constants of the Google reCAPTCHA integration provider.
/// </summary>
public static class ReCaptchaIntegrationConstants
{
    /// <summary>
    /// The technical name of the Google reCAPTCHA integration provider, which is the identifier of its feature.
    /// </summary>
    public const string ProviderName = "OrchardCore.ReCaptcha";

    /// <summary>
    /// The identifier of the feature holding the editor of the reCAPTCHA integration and exposing the
    /// <see cref="CaptchaIntegrationType"/> type, enabled with the Integrations feature.
    /// </summary>
    public const string UIFeatureId = "OrchardCore.ReCaptcha.UI";

    /// <summary>
    /// The technical name of the type of the integrations that protect forms against robots.
    /// </summary>
    /// <remarks>
    /// Another captcha provider exposes the same type, by name, from a feature of its own module, so that it doesn't
    /// depend on Google reCAPTCHA.
    /// </remarks>
    public const string CaptchaIntegrationType = "Captcha";

    /// <summary>
    /// The purpose of the Data Protection protector of the secret key kept in the settings of the integration.
    /// </summary>
    public const string ProtectorName = "OrchardCore.ReCaptcha.SecretKey";

    /// <summary>
    /// The prefix of the name suggested for the secret holding the secret key of the integration.
    /// </summary>
    public const string SecretNamePrefix = "ReCaptcha";
}
