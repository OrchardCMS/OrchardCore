using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Modules;

namespace OrchardCore.Sms.HealthChecks;

// The health check verifies the Twilio integrations, so it is registered with the Twilio provider.
[Feature(TwilioConstants.ProviderName)]
[RequireFeatures("OrchardCore.HealthChecks")]
public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services
            .AddHealthChecks()
            .AddSmsCheck();
    }
}
