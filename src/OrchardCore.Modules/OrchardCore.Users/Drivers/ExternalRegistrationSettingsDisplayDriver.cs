using OrchardCore.Users.Services.Management;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using OrchardCore.DisplayManagement.Entities;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Settings;
using OrchardCore.Users.Models;

namespace OrchardCore.Users.Drivers;

public sealed class ExternalRegistrationSettingsDisplayDriver : SiteDisplayDriver<ExternalRegistrationSettings>
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IAuthorizationService _authorizationService;

    public ExternalRegistrationSettingsDisplayDriver(
        IHttpContextAccessor httpContextAccessor,
        IAuthorizationService authorizationService)
    {
        _httpContextAccessor = httpContextAccessor;
        _authorizationService = authorizationService;
    }

    protected override string SettingsGroupId
        => RegistrationSettingsDisplayDriver.GroupId;

    public override async Task<IDisplayResult> EditAsync(ISite site, ExternalRegistrationSettings settings, BuildEditorContext context)
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (!await _authorizationService.AuthorizeAsync(user, UsersPermissions.ManageUsers))
        {
            return null;
        }

        return Combine(
            Initialize<ExternalRegistrationSettings>("ExternalRegistrationSettings_Edit", model => PopulateViewModel(settings, model))
                .Location(l => l.Zone("Content", "5").Tab(UsersLocalizationSources.ExternalAuthentication, "5").Card(UsersLocalizationSources.Registration, "10"))
                .OnGroup(SettingsGroupId),
            Initialize<ExternalRegistrationSettings>("ExternalRegistrationSettings_Edit__Script", model => PopulateViewModel(settings, model))
                .Location(l => l.Zone("Content", "5.1").Tab(UsersLocalizationSources.ExternalAuthentication, "5").Card(UsersLocalizationSources.UserNameGeneration, "20"))
                .OnGroup(SettingsGroupId)
        );
    }

    public override async Task<IDisplayResult> UpdateAsync(ISite site, ExternalRegistrationSettings settings, UpdateEditorContext context)
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (!await _authorizationService.AuthorizeAsync(user, UsersPermissions.ManageUsers))
        {
            return null;
        }

        var model = UserPolicySettingsEditor.Clone(settings);
        await context.Updater.TryUpdateModelAsync(model, Prefix);
        if (context.Updater.ModelState.IsValid)
        {
            UserPolicySettingsEditor.Apply(settings, model);
        }

        return await EditAsync(site, settings, context);
    }

    private static void PopulateViewModel(ExternalRegistrationSettings settings, ExternalRegistrationSettings model)
    {
        model.DisableNewRegistrations = settings.DisableNewRegistrations;
        model.NoPassword = settings.NoPassword;
        model.NoUsername = settings.NoUsername;
        model.NoEmail = settings.NoEmail;
        model.UseScriptToGenerateUsername = settings.UseScriptToGenerateUsername;
        model.GenerateUsernameScript = settings.GenerateUsernameScript;
    }
}
