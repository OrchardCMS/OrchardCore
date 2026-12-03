using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Entities;
using OrchardCore.Integrations;
using OrchardCore.ReCaptcha.Configuration;
using OrchardCore.Secrets;

namespace OrchardCore.ReCaptcha.Services;

/// <summary>
/// Configures the <see cref="ReCaptchaSettings"/> from the enabled Google reCAPTCHA integration, whose secret key is
/// read from its secret or unprotected.
/// </summary>
/// <remarks>
/// The values bound with <c>ConfigureReCaptchaSettings()</c> from the <c>OrchardCore:ReCaptcha</c> section of the
/// configuration are applied afterwards, so they still take precedence.
/// </remarks>
internal sealed class ReCaptchaIntegrationOptionsConfiguration : IConfigureOptions<ReCaptchaSettings>
{
    private readonly IIntegrationStore _integrationStore;
    private readonly IDataProtectionProvider _dataProtectionProvider;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger _logger;

    public ReCaptchaIntegrationOptionsConfiguration(
        IIntegrationStore integrationStore,
        IDataProtectionProvider dataProtectionProvider,
        IServiceProvider serviceProvider,
        ILogger<ReCaptchaIntegrationOptionsConfiguration> logger)
    {
        _integrationStore = integrationStore;
        _dataProtectionProvider = dataProtectionProvider;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public void Configure(ReCaptchaSettings options)
    {
        var integrations = _integrationStore.GetAllAsync()
            .GetAwaiter()
            .GetResult();

        // The provider has a single integration; the one of the configuration comes first, in case another one was
        // created before the configuration defined it.
        var integration = integrations
            .Where(integration => integration.IsEnabled
                && string.Equals(integration.ProviderName, ReCaptchaIntegrationConstants.ProviderName, StringComparison.Ordinal))
            .OrderByDescending(integration => integration.IsReadOnly)
            .FirstOrDefault();

        if (integration is null || !integration.TryGet<ReCaptchaSettings>(out var settings) || settings is null)
        {
            return;
        }

        options.SiteKey = settings.SiteKey;
        options.SecretKey = _serviceProvider.GetSecretValueAsync(
                settings.SecretKeySecretName,
                settings.SecretKey,
                _dataProtectionProvider.CreateProtector(ReCaptchaIntegrationConstants.ProtectorName),
                _logger)
            .GetAwaiter()
            .GetResult();

        if (!string.IsNullOrWhiteSpace(settings.ReCaptchaScriptUri))
        {
            options.ReCaptchaScriptUri = settings.ReCaptchaScriptUri;
        }

        if (!string.IsNullOrWhiteSpace(settings.ReCaptchaApiUri))
        {
            options.ReCaptchaApiUri = settings.ReCaptchaApiUri;
        }
    }
}
