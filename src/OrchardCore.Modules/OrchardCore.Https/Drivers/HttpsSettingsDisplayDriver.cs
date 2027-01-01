using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Entities;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Environment.Options;
using OrchardCore.Https.Settings;
using OrchardCore.Https.ViewModels;
using OrchardCore.Localization;
using OrchardCore.Settings;

namespace OrchardCore.Https.Drivers;

public sealed class HttpsSettingsDisplayDriver : SiteDisplayDriver<HttpsSettings>
{
    public const string GroupId = "Https";

    private readonly IOptionsUpdateNotifier _optionsUpdateNotifier;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IAuthorizationService _authorizationService;
    private readonly INotifier _notifier;

    internal readonly IHtmlLocalizer H;

    public HttpsSettingsDisplayDriver(
        IOptionsUpdateNotifier optionsUpdateNotifier,
        IHttpContextAccessor httpContextAccessor,
        IAuthorizationService authorizationService,
        INotifier notifier,
        IHtmlLocalizer<HttpsSettingsDisplayDriver> htmlLocalizer)
    {
        _optionsUpdateNotifier = optionsUpdateNotifier;
        _httpContextAccessor = httpContextAccessor;
        _authorizationService = authorizationService;
        _notifier = notifier;
        H = htmlLocalizer;
    }
    protected override string SettingsGroupId
        => GroupId;

    public override async Task<IDisplayResult> EditAsync(ISite site, HttpsSettings settings, BuildEditorContext context)
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (!await _authorizationService.AuthorizeAsync(user, Permissions.ManageHttps))
        {
            return null;
        }

        return Initialize<HttpsSettingsViewModel>("HttpsSettings_Edit", async model =>
        {
            var isHttpsRequest = _httpContextAccessor.HttpContext.Request.IsHttps;

            if (!isHttpsRequest)
            {
                await _notifier.WarningAsync(H["For safety, changing HTTPS-only settings over HTTP has been prevented."]);
            }

            model.StrictTransportSecurityMode = settings.StrictTransportSecurityMode;
            model.IsHttpsRequest = isHttpsRequest;
            model.RequireHttps = settings.RequireHttps;
            model.RequireHttpsPermanent = settings.RequireHttpsPermanent;
            model.SslPort = settings.SslPort ??
                            (isHttpsRequest && !settings.RequireHttps
                                ? _httpContextAccessor.HttpContext.Request.Host.Port
                                : null);
        }).Location(l => l.Zone("Content", "2").Card(CommonLocalizationSources.General, "10"))
        .OnGroup(GroupId);
    }

    public override async Task<IDisplayResult> UpdateAsync(ISite site, HttpsSettings settings, UpdateEditorContext context)
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (!await _authorizationService.AuthorizeAsync(user, Permissions.ManageHttps))
        {
            return null;
        }

        var model = new HttpsSettingsViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        if (!_httpContextAccessor.HttpContext.Request.IsHttps)
        {
            return await EditAsync(site, settings, context);
        }

        settings.StrictTransportSecurityMode = model.StrictTransportSecurityMode;
        settings.RequireHttps = model.RequireHttps;
        settings.RequireHttpsPermanent = model.RequireHttpsPermanent;
        settings.SslPort = model.SslPort;

        _optionsUpdateNotifier
            .RequestUpdate<HttpsSettings>()
            .RequestUpdate<HttpsRedirectionOptions>();

        return await EditAsync(site, settings, context);
    }
}
