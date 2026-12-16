using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.Email.Azure.Models;
using OrchardCore.Email.Services;
using OrchardCore.Integrations;

namespace OrchardCore.Email.Azure.Services;

/// <summary>
/// Registers an email provider for each Azure Communication Services integration, and one for the service set in
/// the configuration.
/// </summary>
public sealed class AzureEmailProviderOptionsConfigurations : IConfigureOptions<EmailProviderOptions>
{
    private readonly IIntegrationStore _integrationStore;
    private readonly IOptionsMonitor<DefaultAzureEmailOptions> _defaultAzureOptions;

    public AzureEmailProviderOptionsConfigurations(
        IIntegrationStore integrationStore,
        IOptionsMonitor<DefaultAzureEmailOptions> defaultAzureOptions)
    {
        _integrationStore = integrationStore;
        _defaultAzureOptions = defaultAzureOptions;
    }

    public void Configure(EmailProviderOptions options)
    {
        var integrations = _integrationStore.GetAllAsync()
            .GetAwaiter()
            .GetResult();

        foreach (var integration in integrations)
        {
            if (!string.Equals(integration.ProviderName, AzureEmailConstants.ProviderName, StringComparison.Ordinal))
            {
                continue;
            }

            // The provider is registered with the identifier of the integration, which the email settings reference.
            options.TryAddProvider(integration.Id, new EmailProviderTypeOptions(typeof(AzureEmailProvider))
            {
                IsEnabled = integration.IsEnabled,
                Factory = serviceProvider => ActivatorUtilities.CreateInstance<AzureEmailProvider>(serviceProvider, integration),
            });
        }

        if (_defaultAzureOptions.CurrentValue.IsEnabled)
        {
            // Only configure the default provider, if settings are provided by the configuration provider.
            options.TryAddProvider(DefaultAzureEmailProvider.TechnicalName, new EmailProviderTypeOptions(typeof(DefaultAzureEmailProvider))
            {
                IsEnabled = true,
            });
        }
    }
}
