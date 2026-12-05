using OrchardCore.Environment.Options;
using OrchardCore.Infrastructure.Entities;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Models;
using OrchardCore.ReCaptcha.Configuration;

namespace OrchardCore.ReCaptcha.Handlers;

/// <summary>
/// Refreshes the <see cref="ReCaptchaSettings"/> when the reCAPTCHA integration changes, without reloading the tenant.
/// </summary>
internal sealed class ReCaptchaIntegrationHandler : IntegrationHandlerBase
{
    private readonly IOptionsUpdateNotifier _optionsUpdateNotifier;

    public ReCaptchaIntegrationHandler(IOptionsUpdateNotifier optionsUpdateNotifier)
    {
        _optionsUpdateNotifier = optionsUpdateNotifier;
    }

    public override Task CreatedAsync(CreatedContext<Integration> context)
        => RequestUpdateAsync(context.Model);

    public override Task UpdatedAsync(UpdatedContext<Integration> context)
        => RequestUpdateAsync(context.Model);

    public override Task DeletedAsync(DeletedContext<Integration> context)
        => RequestUpdateAsync(context.Model);

    private Task RequestUpdateAsync(Integration integration)
    {
        if (string.Equals(integration.ProviderName, ReCaptchaIntegrationConstants.ProviderName, StringComparison.Ordinal))
        {
            _optionsUpdateNotifier.RequestUpdate<ReCaptchaSettings>();
        }

        return Task.CompletedTask;
    }
}
