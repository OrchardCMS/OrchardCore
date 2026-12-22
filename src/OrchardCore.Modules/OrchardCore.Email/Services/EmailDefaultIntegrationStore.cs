using Microsoft.Extensions.Options;
using OrchardCore.Entities;
using OrchardCore.Environment.Options;
using OrchardCore.Integrations;
using OrchardCore.Settings;

namespace OrchardCore.Email.Services;

/// <summary>
/// Keeps the default email integration, the default email provider of the site settings.
/// </summary>
internal sealed class EmailDefaultIntegrationStore : IDefaultIntegrationStore
{
    private readonly ISiteService _siteService;
    private readonly IOptionsMonitor<EmailOptions> _emailOptions;
    private readonly IOptionsUpdateNotifier _optionsUpdateNotifier;

    public EmailDefaultIntegrationStore(
        ISiteService siteService,
        IOptionsMonitor<EmailOptions> emailOptions,
        IOptionsUpdateNotifier optionsUpdateNotifier)
    {
        _siteService = siteService;
        _emailOptions = emailOptions;
        _optionsUpdateNotifier = optionsUpdateNotifier;
    }

    public string IntegrationType
        => EmailConstants.IntegrationType;

    // The email options fall back to an enabled provider when the site settings don't select one.
    public Task<string> GetDefaultIdAsync()
        => Task.FromResult(_emailOptions.CurrentValue.DefaultProviderName);

    public async Task SetDefaultIdAsync(string integrationId)
    {
        var site = await _siteService.LoadSiteSettingsAsync();
        var settings = site.GetOrCreate<EmailSettings>();

        settings.DefaultProviderName = integrationId;
        site.Put(settings);

        await _siteService.UpdateSiteSettingsAsync(site);

        _optionsUpdateNotifier.RequestUpdate<EmailOptions>();
    }
}
