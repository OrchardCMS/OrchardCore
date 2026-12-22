using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OrchardCore.Infrastructure;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Models;
using OrchardCore.Sms.Models;

namespace OrchardCore.Sms.Services;

/// <summary>
/// Sends SMS messages with the settings of a Twilio integration.
/// </summary>
public class TwilioSmsProvider : ISmsProvider
{
    /// <summary>
    /// The technical name of the Twilio provider configured in the site settings, before Twilio accounts were
    /// configured as integrations, and the name of the HTTP client sending the requests to Twilio.
    /// </summary>
    public const string TechnicalName = "Twilio";

    /// <summary>
    /// The purpose of the Data Protection protector of the auth token kept in the settings of Twilio integrations.
    /// </summary>
    public const string ProtectorName = "Twilio";

    private static readonly JsonSerializerOptions s_jsonSerializerOptions = new()
    {
        PropertyNamingPolicy = SnakeCaseNamingPolicy.Instance,
    };

    private readonly string _integrationId;
    private readonly string _integrationName;
    private readonly IIntegrationStore _integrationStore;
    private readonly TwilioOptionsFactory _optionsFactory;
    private readonly ILogger<TwilioSmsProvider> _logger;
    private readonly IHttpClientFactory _httpClientFactory;

    protected readonly IStringLocalizer S;

    public TwilioSmsProvider(
        Integration integration,
        IIntegrationStore integrationStore,
        TwilioOptionsFactory optionsFactory,
        ILogger<TwilioSmsProvider> logger,
        IHttpClientFactory httpClientFactory,
        IStringLocalizer<TwilioSmsProvider> stringLocalizer)
    {
        ArgumentNullException.ThrowIfNull(integration);

        _integrationId = integration.Id;
        _integrationName = integration.Name;
        _integrationStore = integrationStore;
        _optionsFactory = optionsFactory;
        _logger = logger;
        _httpClientFactory = httpClientFactory;
        S = stringLocalizer;
    }

    public LocalizedString Name
        => new(_integrationName, _integrationName);

    public async Task<Result> SendAsync(SmsMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        if (string.IsNullOrEmpty(message.To))
        {
            throw new ArgumentException("A phone number is required in order to send a message.");
        }

        if (string.IsNullOrEmpty(message.Body))
        {
            throw new ArgumentException("A message body is required in order to send a message.");
        }

        try
        {
            // The integration is read again, so that the latest settings are used.
            var integration = await _integrationStore.FindByIdAsync(_integrationId);

            var settings = integration is null
                ? null
                : await _optionsFactory.CreateAsync(integration);

            if (settings is null || !settings.IsEnabled)
            {
                return Result.Failed(S["The Twilio SMS provider is disabled."]);
            }

            var senderNumber = settings.PhoneNumber;

            if (!string.IsNullOrEmpty(message.From))
            {
                senderNumber = message.From;
            }

            var data = new List<KeyValuePair<string, string>>
            {
                new ("From", senderNumber),
                new ("To", message.To),
                new ("Body", message.Body),
            };

            var client = GetHttpClient(settings);
            var response = await client.PostAsync($"{settings.AccountSID}/Messages.json", new FormUrlEncodedContent(data), cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<TwilioMessageResponse>(s_jsonSerializerOptions, cancellationToken);

                if (string.Equals(result.Status, "sent", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(result.Status, "queued", StringComparison.OrdinalIgnoreCase))
                {
                    return Result.Success();
                }

                _logger.LogError("Twilio service was unable to send SMS messages. Error, code: {ErrorCode}, message: {ErrorMessage}", result.ErrorCode, result.ErrorMessage);
            }

            return Result.Failed(S["The SMS message has not been sent."]);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Twilio service was unable to send SMS messages.");

            return Result.Failed(S["The SMS message has not been sent. Error: {0}", ex.Message]);
        }
    }

    private HttpClient GetHttpClient(TwilioOptions settings)
    {
        var token = $"{settings.AccountSID}:{settings.AuthToken}";
        var base64Token = Convert.ToBase64String(Encoding.ASCII.GetBytes(token));

        var client = _httpClientFactory.CreateClient(TechnicalName);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", base64Token);

        return client;
    }
}
