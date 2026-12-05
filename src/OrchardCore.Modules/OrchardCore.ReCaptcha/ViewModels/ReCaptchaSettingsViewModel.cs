using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.Secrets;

namespace OrchardCore.ReCaptcha.ViewModels;

public class ReCaptchaSettingsViewModel
{
    public string SiteKey { get; set; }

    public SecretInputViewModel SecretKey { get; set; } = new();

    /// <summary>
    /// Gets or sets the name suggested for a new secret holding the secret key.
    /// </summary>
    [BindNever]
    public string SecretKeySecretName { get; set; }
}
