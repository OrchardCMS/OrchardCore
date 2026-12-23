namespace OrchardCore.ReCaptcha.ViewModels;

/// <summary>
/// The model of the <c>ReCaptcha</c> shape.
/// </summary>
public class ReCaptchaViewModel
{
    /// <summary>
    /// The culture of the captcha, or <see langword="null"/> to use the default culture of the site.
    /// </summary>
    public string Language { get; set; }

    /// <summary>
    /// The name of the JavaScript function to call when the captcha is loaded.
    /// </summary>
    public string OnLoad { get; set; }
}
