using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.Email.Services;
using OrchardCore.Integrations;

namespace OrchardCore.Email.Smtp.Services;

/// <summary>
/// Registers an email provider for each SMTP integration, and one for the SMTP server set in the configuration.
/// </summary>
public sealed class SmtpProviderOptionsConfigurations : IConfigureOptions<EmailProviderOptions>
{
    private readonly IIntegrationStore _integrationStore;
    private readonly DefaultSmtpOptions _defaultSmtpOptions;

    public SmtpProviderOptionsConfigurations(
        IIntegrationStore integrationStore,
        IOptions<DefaultSmtpOptions> defaultSmtpOptions)
    {
        _integrationStore = integrationStore;
        _defaultSmtpOptions = defaultSmtpOptions.Value;
    }

    public void Configure(EmailProviderOptions options)
    {
        var integrations = _integrationStore.GetAllAsync()
            .GetAwaiter()
            .GetResult();

        foreach (var integration in integrations)
        {
            if (!string.Equals(integration.ProviderName, SmtpIntegrationConstants.ProviderName, StringComparison.Ordinal))
            {
                continue;
            }

            // The provider is registered with the identifier of the integration, which the email settings reference.
            options.TryAddProvider(integration.Id, new EmailProviderTypeOptions(typeof(SmtpEmailProvider))
            {
                IsEnabled = integration.IsEnabled,
                Factory = serviceProvider => ActivatorUtilities.CreateInstance<SmtpEmailProvider>(serviceProvider, integration),
            });
        }

        if (_defaultSmtpOptions.IsEnabled)
        {
            // Only configure the default provider, if settings are provided by the configuration provider.
            options.TryAddProvider(DefaultSmtpEmailProvider.TechnicalName, new EmailProviderTypeOptions(typeof(DefaultSmtpEmailProvider))
            {
                IsEnabled = true,
            });
        }
    }
}
