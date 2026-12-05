using System.Text.Json.Nodes;
using Microsoft.AspNetCore.DataProtection;

namespace OrchardCore.Integrations;

/// <summary>
/// Protects the credentials written in clear text in the properties of an integration, such as in the configuration
/// of a tenant or in a recipe.
/// </summary>
public static class IntegrationCredentialProtection
{
    // The payloads of Data Protection start with a magic header, written 'CfDJ8' in base64url.
    private const string ProtectedPayloadPrefix = "CfDJ8";

    /// <summary>
    /// Protects the credentials of a provider kept in clear text in the properties of an integration.
    /// </summary>
    /// <param name="properties">The properties of the integration.</param>
    /// <param name="providerName">The technical name of the provider of the integration.</param>
    /// <param name="credentials">The credentials described with <c>services.AddIntegrationCredential()</c>.</param>
    /// <param name="dataProtectionProvider">The provider of the Data Protection protectors.</param>
    /// <param name="skipProtectedValues">
    /// Whether values that are already protected, such as the ones exported by a deployment plan, are kept as they are.
    /// </param>
    public static void ProtectClearTextCredentials(
        JsonObject properties,
        string providerName,
        IEnumerable<IntegrationCredential> credentials,
        IDataProtectionProvider dataProtectionProvider,
        bool skipProtectedValues)
    {
        ArgumentNullException.ThrowIfNull(credentials);
        ArgumentNullException.ThrowIfNull(dataProtectionProvider);

        if (properties is null)
        {
            return;
        }

        foreach (var credential in credentials)
        {
            if (!string.Equals(credential.ProviderName, providerName, StringComparison.Ordinal)
                || properties[credential.SettingsName] is not JsonObject settings
                || settings[credential.ValueProperty] is not JsonValue value
                || !value.TryGetValue<string>(out var clearText)
                || string.IsNullOrEmpty(clearText)
                || (skipProtectedValues && clearText.StartsWith(ProtectedPayloadPrefix, StringComparison.Ordinal)))
            {
                continue;
            }

            settings[credential.ValueProperty] = dataProtectionProvider
                .CreateProtector(credential.ProtectorName)
                .Protect(clearText);
        }
    }
}
