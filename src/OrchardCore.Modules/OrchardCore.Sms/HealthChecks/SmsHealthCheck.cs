using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using OrchardCore.Integrations;
using OrchardCore.Sms.Services;

namespace OrchardCore.Sms.HealthChecks;

internal sealed class SmsHealthCheck : IHealthCheck
{
    private readonly ISmsService _smsService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IIntegrationStore _integrationStore;
    private readonly TwilioOptionsFactory _twilioOptionsFactory;

    public SmsHealthCheck(
        ISmsService smsService,
        IHttpClientFactory httpClientFactory,
        IIntegrationStore integrationStore,
        TwilioOptionsFactory twilioOptionsFactory)
    {
        _smsService = smsService;
        _httpClientFactory = httpClientFactory;
        _integrationStore = integrationStore;
        _twilioOptionsFactory = twilioOptionsFactory;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            if (_smsService is null)
            {
                return HealthCheckResult.Unhealthy(description: $"The service '{nameof(ISmsService)}' isn't registered.");
            }

            var integrations = (await _integrationStore.GetAllAsync())
                .Where(integration => integration.IsEnabled && integration.ProviderName == TwilioConstants.ProviderName)
                .ToArray();

            if (integrations.Length == 0)
            {
                return HealthCheckResult.Healthy(description: "No Twilio integration is enabled.");
            }

            foreach (var integration in integrations)
            {
                var options = await _twilioOptionsFactory.CreateAsync(integration);

                if (!await ValidateTwilioCredentialsAsync(options.AccountSID, options.AuthToken))
                {
                    return HealthCheckResult.Unhealthy(description: $"The '{integration.Name}' integration is not connected to the Twilio service.");
                }
            }

            return HealthCheckResult.Healthy();
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(description: "Retrieving the status of the Twilio service failed.", ex);
        }
    }

    private async Task<bool> ValidateTwilioCredentialsAsync(string accountSid, string authToken)
    {
        using var client = _httpClientFactory.CreateClient(TwilioSmsProvider.TechnicalName);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.ASCII.GetBytes($"{accountSid}:{authToken}")));

        var response = await client.GetAsync($"https://api.twilio.com/2010-04-01/Accounts/{accountSid}.json", CancellationToken.None);

        return response.IsSuccessStatusCode;
    }
}
