using Azure.Communication.Sms;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Infrastructure;
using OrchardCore.Sms.Azure.Models;

namespace OrchardCore.Sms.Azure.Services;

public abstract class AzureSmsProviderBase<TOptions> : ISmsProvider
    where TOptions : AzureSmsOptions
{
    private readonly IOptionsMonitor<TOptions> _optionsMonitor;
    private readonly IPhoneFormatValidator _phoneFormatValidator;
    private readonly ILogger _logger;

    private SmsClient _smsClient;

    protected readonly IStringLocalizer S;

    public AzureSmsProviderBase(
        IOptionsMonitor<TOptions> optionsMonitor,
        IPhoneFormatValidator phoneFormatValidator,
        ILogger logger,
        IStringLocalizer stringLocalizer)
        : this(phoneFormatValidator, logger, stringLocalizer)
    {
        _optionsMonitor = optionsMonitor;
    }

    /// <summary>
    /// Initializes a provider whose options are returned by <see cref="GetOptionsAsync"/>, which must be overridden.
    /// </summary>
    protected AzureSmsProviderBase(
        IPhoneFormatValidator phoneFormatValidator,
        ILogger logger,
        IStringLocalizer stringLocalizer)
    {
        _phoneFormatValidator = phoneFormatValidator;
        _logger = logger;
        S = stringLocalizer;
    }

    public abstract LocalizedString Name { get; }

    /// <summary>
    /// Gets the options to send a message with. By default, the current value of the options monitor.
    /// </summary>
    protected virtual ValueTask<TOptions> GetOptionsAsync()
    {
        if (_optionsMonitor is null)
        {
            throw new InvalidOperationException($"'{nameof(GetOptionsAsync)}' must be overridden when no options monitor is provided.");
        }

        return ValueTask.FromResult(_optionsMonitor.CurrentValue);
    }

    /// <summary>
    /// Sends the specified SMS message by using the configured Azure Communication Services SMS provider.
    /// </summary>
    /// <param name="message">The SMS message to send.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A <see cref="Result"/> describing whether the SMS was sent successfully.</returns>
    public virtual async Task<Result> SendAsync(SmsMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var providerOptions = await GetOptionsAsync();

        if (providerOptions is null || !providerOptions.IsEnabled)
        {
            return Result.Failed(S["The Azure Communication Provider is disabled."]);
        }

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Attempting to send an SMS message using Azure Communication service to {Recipient}.", message.To);
        }

        if (string.IsNullOrWhiteSpace(message.To))
        {
            return Result.Failed(new ResultError
            {
                Key = nameof(message.To),
                Message = S["A phone number is required for the recipient.", message.To],
            });
        }

        if (!_phoneFormatValidator.IsValid(message.To))
        {
            return Result.Failed(new ResultError
            {
                Key = nameof(message.To),
                Message = S["Invalid phone number format for the recipient: '{0}'.", message.To],
            });
        }

        if (string.IsNullOrEmpty(message.Body))
        {
            return Result.Failed(new ResultError
            {
                Key = nameof(message.Body),
                Message = S["The message body is required."],
            });
        }

        try
        {
            _smsClient ??= new SmsClient(providerOptions.ConnectionString);

            var senderNumber = providerOptions.PhoneNumber;

            if (!string.IsNullOrEmpty(message.From))
            {
                senderNumber = message.From;
            }

            var response = await _smsClient.SendAsync(senderNumber, message.To, message.Body, options: default, cancellationToken);

            if (response.Value.Successful)
            {
                return Result.Success();
            }

            return Result.Failed(S["The SMS message has not been sent."]);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while sending an SMS using the Azure SMS Provider.");

            return Result.Failed(S["An error occurred while sending an SMS."]);
        }
    }
}
