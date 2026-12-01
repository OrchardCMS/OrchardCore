using System.Text.Json.Nodes;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Environment.Shell.Configuration;
using OrchardCore.Integrations.Models;

namespace OrchardCore.Integrations.Services;

/// <summary>
/// Reads the integrations defined in the <c>OrchardCore:Integrations</c> section of the configuration of a tenant.
/// </summary>
/// <remarks>
/// <code>
/// "OrchardCore": {
///   "Integrations": {
///     "marketing-smtp": {
///       "Name": "Marketing SMTP",
///       "ProviderName": "OrchardCore.Email.Smtp",
///       "IsEnabled": true,
///       "Properties": {
///         "SmtpSettings": { "DefaultSender": "news@example.com", "Host": "smtp.example.com", "Port": 587, "Password": "..." }
///       }
///     }
///   }
/// }
/// </code>
/// Each key is the identifier of an integration. A credential described with <c>services.AddIntegrationCredential()</c>
/// is written in clear text, or referenced with the name of a secret, and is protected when it's read, so that the
/// providers use the integrations of the configuration like the ones created from the admin.
/// </remarks>
public sealed class IntegrationConfigurationReader
{
    /// <summary>
    /// The name of the section of the configuration of a tenant defining integrations.
    /// </summary>
    public const string SectionName = "Integrations";

    private readonly IShellConfiguration _shellConfiguration;
    private readonly IDataProtectionProvider _dataProtectionProvider;
    private readonly IOptions<IntegrationCredentialOptions> _credentialOptions;
    private readonly ILogger _logger;

    private IReadOnlyDictionary<string, Integration> _integrations;

    public IntegrationConfigurationReader(
        IShellConfiguration shellConfiguration,
        IDataProtectionProvider dataProtectionProvider,
        IOptions<IntegrationCredentialOptions> credentialOptions,
        ILogger<IntegrationConfigurationReader> logger)
    {
        _shellConfiguration = shellConfiguration;
        _dataProtectionProvider = dataProtectionProvider;
        _credentialOptions = credentialOptions;
        _logger = logger;
    }

    /// <summary>
    /// Gets the integrations defined in the configuration, by identifier. The configuration of a tenant doesn't change
    /// while it runs, so they are read once.
    /// </summary>
    public IReadOnlyDictionary<string, Integration> GetIntegrations()
        => _integrations ??= Read();

    private Dictionary<string, Integration> Read()
    {
        var integrations = new Dictionary<string, Integration>(StringComparer.OrdinalIgnoreCase);

        foreach (var section in _shellConfiguration.GetSection(SectionName).GetChildren())
        {
            var providerName = section[nameof(Integration.ProviderName)];

            if (string.IsNullOrWhiteSpace(providerName))
            {
                _logger.LogWarning("The integration '{IntegrationId}' of the configuration has no provider and is ignored.", section.Key);

                continue;
            }

            var integration = new Integration
            {
                Id = section.Key,
                Name = string.IsNullOrWhiteSpace(section[nameof(Integration.Name)]) ? section.Key : section[nameof(Integration.Name)].Trim(),
                ProviderName = providerName.Trim(),
                IsEnabled = !bool.TryParse(section[nameof(Integration.IsEnabled)], out var isEnabled) || isEnabled,
                IsReadOnly = true,
                Properties = ToJsonObject(section.GetSection(nameof(Integration.Properties))),
            };

            ProtectCredentials(integration);

            integrations[integration.Id] = integration;
        }

        return integrations;
    }

    private void ProtectCredentials(Integration integration)
    {
        foreach (var credential in _credentialOptions.Value.Credentials)
        {
            if (!string.Equals(credential.ProviderName, integration.ProviderName, StringComparison.Ordinal)
                || integration.Properties[credential.SettingsName] is not JsonObject settings
                || settings[credential.ValueProperty] is not JsonValue value
                || !value.TryGetValue<string>(out var clearText)
                || string.IsNullOrEmpty(clearText))
            {
                continue;
            }

            settings[credential.ValueProperty] = _dataProtectionProvider
                .CreateProtector(credential.ProtectorName)
                .Protect(clearText);
        }
    }

    // The values of the configuration are strings: the booleans are converted, so that the settings can be read from
    // them, while numbers and enumerations are read from strings by the serializer.
    private static JsonObject ToJsonObject(IConfigurationSection section)
    {
        var result = new JsonObject();

        foreach (var child in section.GetChildren())
        {
            if (child.GetChildren().Any())
            {
                result[child.Key] = ToJsonObject(child);
            }
            else if (bool.TryParse(child.Value, out var boolean))
            {
                result[child.Key] = boolean;
            }
            else
            {
                result[child.Key] = child.Value;
            }
        }

        return result;
    }
}
