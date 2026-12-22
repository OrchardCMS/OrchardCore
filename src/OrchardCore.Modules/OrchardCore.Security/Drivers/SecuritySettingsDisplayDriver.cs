using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Localization;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.Security.Services;
using OrchardCore.DisplayManagement.Entities;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Environment.Shell;
using OrchardCore.Localization;
using OrchardCore.Security.Options;
using OrchardCore.Security.Settings;
using OrchardCore.Security.ViewModels;
using OrchardCore.Settings;

namespace OrchardCore.Security.Drivers;

/// <summary>Edits tenant security headers using the shared settings validation.</summary>
public sealed class SecuritySettingsDisplayDriver : SiteDisplayDriver<SecuritySettings>
{
    internal const string GroupId = "SecurityHeaders";

    private readonly IShellReleaseManager _shellReleaseManager;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IAuthorizationService _authorizationService;
    private readonly SecuritySettings _securitySettings;
    private readonly INotifier _notifier;

    internal readonly IHtmlLocalizer H;
    internal readonly IStringLocalizer S;

    protected override string SettingsGroupId
        => GroupId;

    /// <summary>Creates the security header settings editor.</summary>
    public SecuritySettingsDisplayDriver(
        IShellReleaseManager shellReleaseManager,
        IHttpContextAccessor httpContextAccessor,
        IAuthorizationService authorizationService,
        IOptionsSnapshot<SecuritySettings> securitySettings,
        INotifier notifier,
        IHtmlLocalizer<SecuritySettingsDisplayDriver> htmlLocalizer,
        IStringLocalizer<SecuritySettingsDisplayDriver> localizer)
    {
        _shellReleaseManager = shellReleaseManager;
        _httpContextAccessor = httpContextAccessor;
        _authorizationService = authorizationService;
        _securitySettings = securitySettings.Value;
        _notifier = notifier;
        H = htmlLocalizer;
        S = localizer;
    }

    public override async Task<IDisplayResult> EditAsync(ISite site, SecuritySettings settings, BuildEditorContext context)
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (!await _authorizationService.AuthorizeAsync(user, SecurityPermissions.ManageSecurityHeadersSettings))
        {
            return null;
        }

        context.AddTenantReloadWarningWrapper();

        // Set the settings from configuration when AdminSettings are overridden via ConfigureSecuritySettings()
        var currentSettings = settings;
        if (_securitySettings.FromConfiguration)
        {
            currentSettings = _securitySettings;

            await _notifier.InformationAsync(H["The current settings come from configuration sources. Saving the settings will affect the AdminSettings, not the configuration."]);
        }

        void PopulateContentSecurityPolicy(SecuritySettingsViewModel model)
        {
            model.FromConfiguration = currentSettings.FromConfiguration;

            model.ContentSecurityPolicy = currentSettings.ContentSecurityPolicy;

            model.EnableSandbox = currentSettings.ContentSecurityPolicy != null &&
                currentSettings.ContentSecurityPolicy.ContainsKey(ContentSecurityPolicyValue.Sandbox);

            model.UpgradeInsecureRequests = currentSettings.ContentSecurityPolicy != null &&
                currentSettings.ContentSecurityPolicy.ContainsKey(ContentSecurityPolicyValue.UpgradeInsecureRequests);
        }

        var contentSecurityPolicyShapeResult = Initialize<SecuritySettingsViewModel>("ContentSecurityPolicySettings_Edit", PopulateContentSecurityPolicy)
            .Location(l => l.Zone("Content", "2").Tab(SecurityLocalizationSources.ContentSecurityPolicy, "5").Card(CommonLocalizationSources.General, "10"))
            .OnGroup(SettingsGroupId);

        var contentSecurityPolicyDirectivesShapeResult = Initialize<SecuritySettingsViewModel>("ContentSecurityPolicySettings_Edit__Directives", PopulateContentSecurityPolicy)
            .Location(l => l.Zone("Content", "2.1").Tab(SecurityLocalizationSources.ContentSecurityPolicy, "5").Card(SecurityLocalizationSources.Directives, "20"))
            .OnGroup(SettingsGroupId);

        var permissionsPolicyShapeResult = Initialize<SecuritySettingsViewModel>("PermissionsPolicySettings_Edit", model
            => model.PermissionsPolicy = currentSettings.PermissionsPolicy)
            .Location(l => l.Zone("Content", "2").Tab(SecurityLocalizationSources.PermissionsPolicy, "10").Card(SecurityLocalizationSources.Features, "10"))
            .OnGroup(SettingsGroupId);

        var referrerPolicyShapeResult = Initialize<SecuritySettingsViewModel>("ReferrerPolicySettings_Edit", model
            => model.ReferrerPolicy = currentSettings.ReferrerPolicy)
            .Location(l => l.Zone("Content", "2").Tab(SecurityLocalizationSources.ReferrerPolicy, "15").Card(SecurityLocalizationSources.Policy, "10"))
            .OnGroup(SettingsGroupId);

        return Combine(contentSecurityPolicyShapeResult, contentSecurityPolicyDirectivesShapeResult, permissionsPolicyShapeResult, referrerPolicyShapeResult);
    }

    public override async Task<IDisplayResult> UpdateAsync(ISite site, SecuritySettings settings, UpdateEditorContext context)
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (!await _authorizationService.AuthorizeAsync(user, SecurityPermissions.ManageSecurityHeadersSettings))
        {
            return null;
        }

        var model = new SecuritySettingsViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        PrepareContentSecurityPolicyValues(model);

        var proposed = new SecuritySettings
        {
            ContentSecurityPolicy = model.ContentSecurityPolicy,
            PermissionsPolicy = model.PermissionsPolicy,
            ReferrerPolicy = model.ReferrerPolicy,
        };
        foreach (var error in SecuritySettingsEditor.Validate(proposed, S))
        {
            foreach (var message in error.Value)
            {
                context.Updater.ModelState.AddModelError(Prefix, error.Key, message);
            }
        }
        if (context.Updater.ModelState.IsValid && SecuritySettingsEditor.Apply(settings, proposed))
        {
            _shellReleaseManager.RequestRelease();
        }

        return await EditAsync(site, settings, context);
    }

    private static void PrepareContentSecurityPolicyValues(SecuritySettingsViewModel model)
    {
        if (!model.EnableSandbox)
        {
            model.ContentSecurityPolicy.Remove(ContentSecurityPolicyValue.Sandbox);
        }
        else if (!model.ContentSecurityPolicy.TryGetValue(ContentSecurityPolicyValue.Sandbox, out _))
        {
            model.ContentSecurityPolicy[ContentSecurityPolicyValue.Sandbox] = null;
        }

        if (!model.UpgradeInsecureRequests)
        {
            model.ContentSecurityPolicy.Remove(ContentSecurityPolicyValue.UpgradeInsecureRequests);
        }
        else
        {
            model.ContentSecurityPolicy[ContentSecurityPolicyValue.UpgradeInsecureRequests] = null;
        }
    }
}
