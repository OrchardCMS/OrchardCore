namespace OrchardCore.Integrations;

/// <summary>
/// Suggests names for the secrets holding the credentials of integrations.
/// </summary>
public static class IntegrationSecretNames
{
    /// <summary>
    /// Suggests the name of the secret holding a credential of an integration, e.g. <c>Smtp.Company-SMTP.Password</c>.
    /// </summary>
    /// <param name="prefix">The prefix of the provider, e.g. <c>Smtp</c>.</param>
    /// <param name="integrationName">The name of the integration.</param>
    /// <param name="credentialName">The name of the credential, e.g. <c>Password</c>.</param>
    public static string Suggest(string prefix, string integrationName, string credentialName)
    {
        var characters = (integrationName ?? string.Empty)
            .Select(c => char.IsLetterOrDigit(c) ? c : '-')
            .ToArray();

        var segment = new string(characters).Trim('-');

        if (segment.Length == 0)
        {
            segment = "Default";
        }

        return $"{prefix}.{segment}.{credentialName}";
    }
}
