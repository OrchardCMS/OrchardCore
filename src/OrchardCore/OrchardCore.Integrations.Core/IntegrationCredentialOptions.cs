using Microsoft.Extensions.Localization;

namespace OrchardCore.Integrations;

/// <summary>
/// Describes the credentials kept in the settings of integrations, so that they can be moved to secrets.
/// </summary>
public sealed class IntegrationCredentialOptions
{
    /// <summary>
    /// Gets the credentials of the integration providers.
    /// </summary>
    public IList<IntegrationCredential> Credentials { get; } = [];
}

/// <summary>
/// Describes a credential kept, protected with Data Protection, in the settings of the integrations of a provider.
/// </summary>
public sealed class IntegrationCredential
{
    /// <summary>
    /// Gets or sets the technical name of the provider.
    /// </summary>
    public string ProviderName { get; set; }

    /// <summary>
    /// Gets or sets the name of the settings object in the properties of the integration, e.g. <c>SmtpSettings</c>.
    /// </summary>
    public string SettingsName { get; set; }

    /// <summary>
    /// Gets or sets the name of the property holding the protected value, e.g. <c>Password</c>.
    /// </summary>
    public string ValueProperty { get; set; }

    /// <summary>
    /// Gets or sets the name of the property holding the name of the secret, e.g. <c>PasswordSecretName</c>.
    /// </summary>
    public string SecretNameProperty { get; set; }

    /// <summary>
    /// Gets or sets the purpose of the Data Protection protector of the value.
    /// </summary>
    public string ProtectorName { get; set; }

    /// <summary>
    /// Gets or sets the prefix of the name suggested for the secret, e.g. <c>Smtp</c>.
    /// </summary>
    public string SecretNamePrefix { get; set; }

    /// <summary>
    /// Gets or sets the name of the credential shown to users.
    /// </summary>
    public LocalizedString DisplayName { get; set; }
}
