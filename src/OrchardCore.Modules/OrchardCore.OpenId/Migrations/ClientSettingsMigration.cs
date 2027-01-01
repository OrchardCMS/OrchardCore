using System.Text.Json;
using System.Text.Json.Nodes;
using OrchardCore.Data.Migration;
using OrchardCore.OpenId.Services;
using OrchardCore.OpenId.Settings;
using OrchardCore.Settings;

namespace OrchardCore.OpenId.Migrations;

/// <summary>
/// Moves the client settings the client feature kept in the site settings, before it managed several clients, to a
/// client named <see cref="OpenIdConstants.Client.DefaultProviderName"/>. The name is the authentication scheme of those
/// settings and keeps their default callback paths, so the users linked to the identity provider keep signing in.
/// </summary>
public sealed class ClientSettingsMigration : DataMigration
{
    private readonly ISiteService _siteService;
    private readonly IOpenIdClientRegistrationService _registrationService;

    public ClientSettingsMigration(
        ISiteService siteService,
        IOpenIdClientRegistrationService registrationService)
    {
        _siteService = siteService;
        _registrationService = registrationService;
    }

    public async Task<int> CreateAsync()
    {
        var site = await _siteService.LoadSiteSettingsAsync();

        if (!site.Properties.TryGetPropertyValue(nameof(OpenIdClientSettings), out var node) || node is null)
        {
            return 1;
        }

        var settings = node.ToObject<OpenIdClientSettings>(JOptions.Default);

        // The settings are empty until the client is configured, and a client created since then is kept.
        if (settings is not null &&
            (settings.Authority is not null || !string.IsNullOrEmpty(settings.ClientId)) &&
            await _registrationService.LoadRegistrationAsync(OpenIdConstants.Client.DefaultProviderName) is null)
        {
            await _registrationService.UpdateRegistrationAsync(OpenIdClientRegistration.FromSettings(settings));
        }

        site.Properties.Remove(nameof(OpenIdClientSettings));
        await _siteService.UpdateSiteSettingsAsync(site);

        return 1;
    }
}
