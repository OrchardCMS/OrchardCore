using Microsoft.Extensions.Options;
using OrchardCore.Entities;
using OrchardCore.Integrations;
using OrchardCore.Settings;

namespace OrchardCore.Sms.Services;

/// <summary>
/// Keeps the default SMS integration, the default SMS provider of the site settings.
/// </summary>
internal sealed class SmsDefaultIntegrationStore : IDefaultIntegrationStore
{
    private readonly ISiteService _siteService;
    private readonly IOptionsMonitor<SmsProviderOptions> _smsProviderOptions;

    public SmsDefaultIntegrationStore(
        ISiteService siteService,
        IOptionsMonitor<SmsProviderOptions> smsProviderOptions)
    {
        _siteService = siteService;
        _smsProviderOptions = smsProviderOptions;
    }

    public string IntegrationType
        => SmsConstants.IntegrationType;

    public async Task<string> GetDefaultIdAsync()
    {
        var settings = await _siteService.GetSettingsAsync<SmsSettings>();
        var providers = _smsProviderOptions.CurrentValue.Providers;

        // Like the SMS provider resolver, the last enabled provider is used when the site settings don't select an
        // enabled one.
        if (!string.IsNullOrEmpty(settings.DefaultProviderName)
            && providers.TryGetValue(settings.DefaultProviderName, out var provider)
            && provider.IsEnabled)
        {
            return settings.DefaultProviderName;
        }

        return providers.LastOrDefault(entry => entry.Value.IsEnabled).Key;
    }

    public async Task SetDefaultIdAsync(string integrationId)
    {
        var site = await _siteService.LoadSiteSettingsAsync();
        var settings = site.GetOrCreate<SmsSettings>();

        settings.DefaultProviderName = integrationId;
        site.Put(settings);

        await _siteService.UpdateSiteSettingsAsync(site);
    }
}
