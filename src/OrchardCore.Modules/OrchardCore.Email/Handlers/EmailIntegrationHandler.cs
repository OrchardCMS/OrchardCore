using OrchardCore.Email.Services;
using OrchardCore.Entities;
using OrchardCore.Environment.Options;
using OrchardCore.Infrastructure.Entities;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Models;
using OrchardCore.Settings;

namespace OrchardCore.Email.Handlers;

/// <summary>
/// Refreshes the email providers when an email integration changes, and keeps the default email provider pointing
/// to an existing integration.
/// </summary>
internal sealed class EmailIntegrationHandler : IntegrationHandlerBase
{
    private readonly IIntegrationProviderManager _providerManager;
    private readonly IOptionsUpdateNotifier _optionsUpdateNotifier;
    private readonly ISiteService _siteService;

    public EmailIntegrationHandler(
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
        if (!await IsEmailIntegrationAsync(context.Model))
        {
            return;
        }

        var site = await _siteService.LoadSiteSettingsAsync();
        var settings = site.GetOrCreate<EmailSettings>();

        if (string.Equals(settings.DefaultProviderName, context.Model.Id, StringComparison.Ordinal))
        {
            settings.DefaultProviderName = null;
            site.Put(settings);

            await _siteService.UpdateSiteSettingsAsync(site);
        }

        RequestUpdates();
    }

    private async Task SavedAsync(Integration integration)
    {
        if (!await IsEmailIntegrationAsync(integration))
        {
            return;
        }

        if (integration.IsEnabled)
        {
            var site = await _siteService.LoadSiteSettingsAsync();
            var settings = site.GetOrCreate<EmailSettings>();

            // When the first email integration is enabled, it becomes the default one.
            if (string.IsNullOrEmpty(settings.DefaultProviderName))
            {
                settings.DefaultProviderName = integration.Id;
                site.Put(settings);

                await _siteService.UpdateSiteSettingsAsync(site);
            }
        }

        RequestUpdates();
    }

    private void RequestUpdates()
        => _optionsUpdateNotifier
            .RequestUpdate<EmailProviderOptions>()
            .RequestUpdate<EmailOptions>();

    private async Task<bool> IsEmailIntegrationAsync(Integration integration)
    {
        var provider = await _providerManager.FindByNameAsync(integration.ProviderName);

        return string.Equals(provider?.Type.Name, EmailConstants.IntegrationType, StringComparison.OrdinalIgnoreCase);
    }
}
