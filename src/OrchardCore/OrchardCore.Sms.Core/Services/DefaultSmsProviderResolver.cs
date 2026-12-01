using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Environment.Shell.Builders;
using OrchardCore.Settings;

namespace OrchardCore.Sms.Services;

public class DefaultSmsProviderResolver : ISmsProviderResolver
{
    private readonly ISiteService _siteService;
    private readonly ILogger _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly IOptionsMonitor<SmsProviderOptions> _smsProviderOptions;

    public DefaultSmsProviderResolver(
        ISiteService siteService,
        ILogger<DefaultSmsProviderResolver> logger,
        IOptionsMonitor<SmsProviderOptions> smsProviderOptions,
        IServiceProvider serviceProvider)
    {
        _siteService = siteService;
        _logger = logger;
        _serviceProvider = serviceProvider;
        _smsProviderOptions = smsProviderOptions;
    }

    public async Task<ISmsProvider> GetAsync(string name = null)
    {
        var smsProviderOptions = _smsProviderOptions.CurrentValue;
        var useDefault = string.IsNullOrEmpty(name);

        if (useDefault)
        {
            var settings = await _siteService.GetSettingsAsync<SmsSettings>();

            name = settings.DefaultProviderName;
        }

        // The default provider is skipped when it's disabled, like a disabled integration.
        if (name != null
            && smsProviderOptions.Providers.TryGetValue(name, out var providerType)
            && (!useDefault || providerType.IsEnabled))
        {
            return Create(providerType);
        }

        if (useDefault && smsProviderOptions.Providers.Count > 0)
        {
            return Create(smsProviderOptions.Providers.Values.LastOrDefault(provider => provider.IsEnabled)
                ?? smsProviderOptions.Providers.Values.Last());
        }

        if (_logger.IsEnabled(LogLevel.Error))
        {
            _logger.LogError("No SMS provider registered to match the given name {Name}.", name);
        }

        return null;
    }

    private ISmsProvider Create(SmsProviderTypeOptions providerType)
        => providerType.Factory is not null
            ? providerType.Factory(_serviceProvider)
            : _serviceProvider.CreateInstance<ISmsProvider>(providerType.Type);
}
