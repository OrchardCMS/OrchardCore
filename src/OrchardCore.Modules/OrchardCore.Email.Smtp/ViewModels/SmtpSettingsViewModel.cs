using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.Secrets;

namespace OrchardCore.Email.Smtp.ViewModels;

public class SmtpSettingsViewModel
{
    public string DefaultSender { get; set; }

    public string Host { get; set; }

    [Range(0, 65535)]
    public int Port { get; set; } = 25;

    public bool AutoSelectEncryption { get; set; } = true;

    public bool RequireCredentials { get; set; }

    public bool UseDefaultCredentials { get; set; }

    public SmtpEncryptionMethod EncryptionMethod { get; set; }

    public string UserName { get; set; }

    public SecretInputViewModel Password { get; set; } = new();

    public string ProxyHost { get; set; }

    public int ProxyPort { get; set; }

    public bool IgnoreInvalidSslCertificate { get; set; }

    public SmtpDeliveryMethod DeliveryMethod { get; set; }

    public string PickupDirectoryLocation { get; set; } = Services.SmtpPickupDirectoryResolver.DefaultPickupDirectoryLocation;

    /// <summary>
    /// Gets or sets the name suggested for a new secret holding the password.
    /// </summary>
    [BindNever]
    public string PasswordSecretName { get; set; }
}
