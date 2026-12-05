using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.Secrets;

namespace OrchardCore.Sms.Azure.ViewModels;

public class AzureSettingsViewModel
{
    public SecretInputViewModel ConnectionString { get; set; } = new();

    public string PhoneNumber { get; set; }

    /// <summary>
    /// Gets or sets the name suggested for a new secret holding the connection string.
    /// </summary>
    [BindNever]
    public string ConnectionStringSecretName { get; set; }
}
