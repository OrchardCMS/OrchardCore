namespace OrchardCore.ReCaptcha.Configuration;

public class ReCaptchaSettings
{
    public string SiteKey { get; set; }

    /// <summary>
    /// Gets or sets the secret key. In the settings of a reCAPTCHA integration, the value is protected with Data
    /// Protection; in the options used at run time, it's the clear value.
    /// </summary>
    public string SecretKey { get; set; }

    /// <summary>
    /// Gets or sets the name of the secret holding the secret key, which takes precedence over <see cref="SecretKey"/>
    /// in the settings of a reCAPTCHA integration.
    /// </summary>
    public string SecretKeySecretName { get; set; }

    public string ReCaptchaScriptUri { get; set; } = Constants.ReCaptchaScriptUri;

    public string ReCaptchaApiUri { get; set; } = Constants.ReCaptchaApiUri;

    private bool? _configurationExists;

    public bool ConfigurationExists()
        => _configurationExists ??= !string.IsNullOrWhiteSpace(SiteKey)
        && !string.IsNullOrWhiteSpace(SecretKey)
        && !string.IsNullOrWhiteSpace(ReCaptchaApiUri);

    [Obsolete($"This method is obsolete and will be removed in future releases. Instead use {nameof(ConfigurationExists)}.")]
    public bool IsValid()
        => ConfigurationExists();
}
