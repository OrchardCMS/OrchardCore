using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Entities;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Localization;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.Settings;
using OrchardCore.Users.Models;

namespace OrchardCore.Users.Drivers;

public sealed class TwoFactorLoginSettingsDisplayDriver : SiteDisplayDriver<TwoFactorLoginSettings>
{
    private readonly IStringLocalizerFactory _localizerFactory;

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IAuthorizationService _authorizationService;

    internal readonly IStringLocalizer S;

    protected override string SettingsGroupId
        => LoginSettingsDisplayDriver.GroupId;

    public TwoFactorLoginSettingsDisplayDriver(
        IHttpContextAccessor httpContextAccessor,
        IAuthorizationService authorizationService,
        IStringLocalizer<TwoFactorLoginSettingsDisplayDriver> stringLocalizer,
        IStringLocalizerFactory localizerFactory)
    {
        _localizerFactory = localizerFactory;
        _httpContextAccessor = httpContextAccessor;
        _authorizationService = authorizationService;
        S = stringLocalizer;
    }

    public override IDisplayResult Edit(ISite site, TwoFactorLoginSettings settings, BuildEditorContext c)
    {
        return Initialize<TwoFactorLoginSettings>("TwoFactorLoginSettings_Edit", model =>
        {
            model.NumberOfRecoveryCodesToGenerate = settings.NumberOfRecoveryCodesToGenerate;
            model.RequireTwoFactorAuthentication = settings.RequireTwoFactorAuthentication;
            model.AllowRememberClientTwoFactorAuthentication = settings.AllowRememberClientTwoFactorAuthentication;
        }).Location(l => l.Zone("Content", "5").Tab("Two-Factor Authentication").Card(_localizerFactory.Localize(CommonLocalizationSources.General), "10"))
        .RenderWhen(static (driver) => driver._authorizationService.AuthorizeAsync(driver._httpContextAccessor.HttpContext?.User, UsersPermissions.ManageUsers), this)
        .OnGroup(SettingsGroupId);
    }

    public override async Task<IDisplayResult> UpdateAsync(ISite site, TwoFactorLoginSettings settings, UpdateEditorContext context)
    {
        if (!await _authorizationService.AuthorizeAsync(_httpContextAccessor.HttpContext?.User, UsersPermissions.ManageUsers))
        {
            return null;
        }

        await context.Updater.TryUpdateModelAsync(settings, Prefix);

        if (settings.NumberOfRecoveryCodesToGenerate < 1)
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(settings.NumberOfRecoveryCodesToGenerate), S["The number of recovery codes to generate must be greater than 0."]);
        }

        return Edit(site, settings, context);
    }
}
