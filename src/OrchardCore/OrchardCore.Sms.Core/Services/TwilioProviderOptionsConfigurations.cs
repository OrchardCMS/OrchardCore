using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.Integrations;

namespace OrchardCore.Sms.Services;

/// <summary>
/// Registers an SMS provider for each Twilio integration.
/// </summary>
public sealed class TwilioProviderOptionsConfigurations : IConfigureOptions<SmsProviderOptions>
{
    private readonly IIntegrationStore _integrationStore;

    public TwilioProviderOptionsConfigurations(IIntegrationStore integrationStore)
    {
        _integrationStore = integrationStore;
    }

    public void Configure(SmsProviderOptions options)
    {
        var integrations = _integrationStore.GetAllAsync()
            .GetAwaiter()
            .GetResult();

        foreach (var integration in integrations)
        {
            if (!string.Equals(integration.ProviderName, TwilioConstants.ProviderName, StringComparison.Ordinal))
            {
                continue;
            }

            // The provider is registered with the identifier of the integration, which the SMS settings reference.
            options.TryAddProvider(integration.Id, new SmsProviderTypeOptions(typeof(TwilioSmsProvider))
            {
                IsEnabled = integration.IsEnabled,
                DisplayName = integration.Name,
                Factory = serviceProvider => ActivatorUtilities.CreateInstance<TwilioSmsProvider>(serviceProvider, integration),
            });
        }
    }
}
