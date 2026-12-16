using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.Secrets;

namespace OrchardCore.Sms.ViewModels;

public class TwilioSettingsViewModel
{
    public string PhoneNumber { get; set; }

    public string AccountSID { get; set; }

    public SecretInputViewModel AuthToken { get; set; } = new();

    /// <summary>
    /// Gets or sets the name suggested for a new secret holding the auth token.
    /// </summary>
    [BindNever]
    public string AuthTokenSecretName { get; set; }
}
