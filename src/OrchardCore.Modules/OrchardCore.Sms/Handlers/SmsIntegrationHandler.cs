using OrchardCore.Entities;
using OrchardCore.Environment.Options;
using OrchardCore.Infrastructure.Entities;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Models;
using OrchardCore.Settings;

namespace OrchardCore.Sms.Handlers;

/// <summary>
/// Refreshes the SMS providers when an SMS integration changes, and keeps the default SMS provider pointing to an
/// existing integration.
/// </summary>
internal sealed class SmsIntegrationHandler : IntegrationHandlerBase
{
    private readonly IIntegrationProviderManager _providerManager;
    private readonly IOptionsUpdateNotifier _optionsUpdateNotifier;
    private readonly ISiteService _siteService;

    public SmsIntegrationHandler(
        IIntegrationProviderManager providerManager,
        IOptionsUpdateNotifier optionsUpdateNotifier,
        ISiteService siteService)
    {
        _providerManager = providerManager;
        _optionsUpdateNotifier = optionsUpdateNotifier;
        _siteService = siteService;
    }

    public override Task CreatedAsync(CreatedContext<Integration> context)
        => SavedAsync(context.Model);

    public override Task UpdatedAsync(UpdatedContext<Integration> context)
        => SavedAsync(context.Model);

    public override async Task DeletedAsync(DeletedContext<Integration> context)
    {
        if (!await IsSmsIntegrationAsync(context.Model))
        {
            return;
        }

        var site = await _siteService.LoadSiteSettingsAsync();
        var settings = site.GetOrCreate<SmsSettings>();

        if (string.Equals(settings.DefaultProviderName, context.Model.Id, StringComparison.Ordinal))
        {
            settings.DefaultProviderName = null;
            site.Put(settings);

            await _siteService.UpdateSiteSettingsAsync(site);
        }

        _optionsUpdateNotifier.RequestUpdate<SmsProviderOptions>();
    }

    private async Task SavedAsync(Integration integration)
    {
        if (!await IsSmsIntegrationAsync(integration))
        {
            return;
        }

        if (integration.IsEnabled)
        {
            var site = await _siteService.LoadSiteSettingsAsync();
            var settings = site.GetOrCreate<SmsSettings>();

            // When the first SMS integration is enabled, it becomes the default one.
            if (string.IsNullOrEmpty(settings.DefaultProviderName))
            {
                settings.DefaultProviderName = integration.Id;
                site.Put(settings);

                await _siteService.UpdateSiteSettingsAsync(site);
            }
        }

        _optionsUpdateNotifier.RequestUpdate<SmsProviderOptions>();
    }

    private async Task<bool> IsSmsIntegrationAsync(Integration integration)
    {
        var provider = await _providerManager.FindByNameAsync(integration.ProviderName);

        return string.Equals(provider?.Type.Name, SmsConstants.IntegrationType, StringComparison.OrdinalIgnoreCase);
    }
}
