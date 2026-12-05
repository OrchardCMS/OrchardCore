using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.Secrets;

namespace OrchardCore.Email.Azure.ViewModels;

public class AzureEmailSettingsViewModel
{
    [EmailAddress]
    public string DefaultSender { get; set; }

    public SecretInputViewModel ConnectionString { get; set; } = new();

    /// <summary>
    /// Gets or sets the name suggested for a new secret holding the connection string.
    /// </summary>
    [BindNever]
    public string ConnectionStringSecretName { get; set; }
}
