using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.Integrations;
using OrchardCore.Sms.Azure.Models;

namespace OrchardCore.Sms.Azure.Services;

/// <summary>
/// Registers an SMS provider for each Azure Communication Services integration, and one for the service set in the
/// configuration.
/// </summary>
public sealed class AzureSmsProviderOptionsConfigurations : IConfigureOptions<SmsProviderOptions>
{
    private readonly IIntegrationStore _integrationStore;
    private readonly DefaultAzureSmsOptions _defaultAzureOptions;

    public AzureSmsProviderOptionsConfigurations(
        IIntegrationStore integrationStore,
        IOptions<DefaultAzureSmsOptions> defaultAzureOptions)
    {
        _integrationStore = integrationStore;
        _defaultAzureOptions = defaultAzureOptions.Value;
    }

    public void Configure(SmsProviderOptions options)
    {
        var integrations = _integrationStore.GetAllAsync()
            .GetAwaiter()
            .GetResult();

        foreach (var integration in integrations)
        {
            if (!string.Equals(integration.ProviderName, AzureSmsConstants.ProviderName, StringComparison.Ordinal))
            {
                continue;
            }

            // The provider is registered with the identifier of the integration, which the SMS settings reference.
            options.TryAddProvider(integration.Id, new SmsProviderTypeOptions(typeof(AzureSmsProvider))
            {
                IsEnabled = integration.IsEnabled,
                DisplayName = integration.Name,
                Factory = serviceProvider => ActivatorUtilities.CreateInstance<AzureSmsProvider>(serviceProvider, integration),
            });
        }

        if (_defaultAzureOptions.IsEnabled)
        {
            // Configure the default provider only if settings are supplied by the configuration provider.
            options.TryAddProvider(DefaultAzureSmsProvider.TechnicalName, new SmsProviderTypeOptions(typeof(DefaultAzureSmsProvider))
            {
                IsEnabled = true,
            });
        }
    }
}
