using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using OrchardCore.DisplayManagement.Entities;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Environment.Options;
using OrchardCore.ReverseProxy.Settings;
using OrchardCore.ReverseProxy.ViewModels;
using OrchardCore.Settings;

namespace OrchardCore.ReverseProxy.Drivers;

public sealed class ReverseProxySettingsDisplayDriver : SiteDisplayDriver<ReverseProxySettings>
{
    public const string GroupId = "ReverseProxy";

    private readonly IOptionsUpdateNotifier _optionsUpdateNotifier;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IAuthorizationService _authorizationService;

    private readonly ReverseProxySettings _reverseProxySettings;
    private readonly INotifier _notifier;

    internal readonly IHtmlLocalizer H;

    public ReverseProxySettingsDisplayDriver(
        IOptionsUpdateNotifier optionsUpdateNotifier,
        IHttpContextAccessor httpContextAccessor,
        IAuthorizationService authorizationService,
        IOptionsSnapshot<ReverseProxySettings> reverseProxySettings,
        INotifier notifier,
        IHtmlLocalizer<ReverseProxySettingsDisplayDriver> htmlLocalizer)
    {
        _optionsUpdateNotifier = optionsUpdateNotifier;
        _httpContextAccessor = httpContextAccessor;
        _authorizationService = authorizationService;
        _reverseProxySettings = reverseProxySettings.Value;
        _notifier = notifier;
        H = htmlLocalizer;
    }

    protected override string SettingsGroupId
        => GroupId;

    public override async Task<IDisplayResult> EditAsync(ISite site, ReverseProxySettings settings, BuildEditorContext context)
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (!await _authorizationService.AuthorizeAsync(user, Permissions.ManageReverseProxySettings))
        {
            return null;
        }

        // Set the settings from configuration when AdminSettings are overridden via ConfigureReverseProxySettings()
        var currentSettings = settings;
        if (_reverseProxySettings.FromConfiguration)
        {
            currentSettings = _reverseProxySettings;

            await _notifier.InformationAsync(H["The current settings come from configuration sources. Saving the settings will affect the AdminSettings, not the configuration."]);
        }

        return Initialize<ReverseProxySettingsViewModel>("ReverseProxySettings_Edit", model =>
        {
            model.EnableXForwardedFor = currentSettings.ForwardedHeaders.HasFlag(ForwardedHeaders.XForwardedFor);
            model.EnableXForwardedHost = currentSettings.ForwardedHeaders.HasFlag(ForwardedHeaders.XForwardedHost);
            model.EnableXForwardedProto = currentSettings.ForwardedHeaders.HasFlag(ForwardedHeaders.XForwardedProto);
        }).Location(l => l.Zone("Content", "2").Card(ReverseProxyLocalizationSources.ForwardedHeaders, "10"))
        .OnGroup(SettingsGroupId);
    }

    public override async Task<IDisplayResult> UpdateAsync(ISite site, ReverseProxySettings settings, UpdateEditorContext context)
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (!await _authorizationService.AuthorizeAsync(user, Permissions.ManageReverseProxySettings))
        {
            return null;
        }

        var model = new ReverseProxySettingsViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        settings.ForwardedHeaders = ForwardedHeaders.None;

        if (model.EnableXForwardedFor)
        {
            settings.ForwardedHeaders |= ForwardedHeaders.XForwardedFor;
        }

        if (model.EnableXForwardedHost)
        {
            settings.ForwardedHeaders |= ForwardedHeaders.XForwardedHost;
        }

        if (model.EnableXForwardedProto)
        {
            settings.ForwardedHeaders |= ForwardedHeaders.XForwardedProto;
        }

        // The forwarded headers options are built from the reverse proxy settings, so they are updated after them.
        _optionsUpdateNotifier
            .RequestUpdate<ReverseProxySettings>()
            .RequestUpdate<ForwardedHeadersOptions>();

        return await EditAsync(site, settings, context);
    }
}
