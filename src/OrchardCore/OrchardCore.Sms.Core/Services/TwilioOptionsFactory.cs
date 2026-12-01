using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging;
using OrchardCore.Entities;
using OrchardCore.Integrations.Models;
using OrchardCore.Secrets;
using OrchardCore.Sms.Models;

namespace OrchardCore.Sms.Services;

/// <summary>
/// Creates the <see cref="TwilioOptions"/> a Twilio integration sends SMS messages with, from its <see cref="TwilioSettings"/>.
/// </summary>
public sealed class TwilioOptionsFactory
{
    private readonly IDataProtectionProvider _dataProtectionProvider;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger _logger;

    public TwilioOptionsFactory(
        IDataProtectionProvider dataProtectionProvider,
        IServiceProvider serviceProvider,
        ILogger<TwilioOptionsFactory> logger)
    {
        _dataProtectionProvider = dataProtectionProvider;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    /// <summary>
    /// Creates the options of a Twilio integration, with the auth token read from its secret or unprotected.
    /// The options are disabled when the integration is, or when its settings are incomplete.
    /// </summary>
    /// <param name="integration">The Twilio integration.</param>
    public async Task<TwilioOptions> CreateAsync(Integration integration)
    {
        ArgumentNullException.ThrowIfNull(integration);

        var settings = integration.GetOrCreate<TwilioSettings>();

        var options = new TwilioOptions
        {
            PhoneNumber = settings.PhoneNumber,
            AccountSID = settings.AccountSID,
            AuthToken = await _serviceProvider.GetSecretValueAsync(
                settings.AuthTokenSecretName,
                settings.AuthToken,
                _dataProtectionProvider.CreateProtector(TwilioSmsProvider.ProtectorName),
                _logger),
        };

        options.IsEnabled = integration.IsEnabled
            && !string.IsNullOrWhiteSpace(options.PhoneNumber)
            && !string.IsNullOrWhiteSpace(options.AccountSID)
            && !string.IsNullOrWhiteSpace(options.AuthToken);

        return options;
    }
}
