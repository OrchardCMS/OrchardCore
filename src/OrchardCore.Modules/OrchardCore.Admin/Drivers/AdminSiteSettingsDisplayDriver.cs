using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using OrchardCore.Admin.Models;
using OrchardCore.Admin.ViewModels;
using OrchardCore.DisplayManagement.Entities;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Environment.Options;
using OrchardCore.Settings;

namespace OrchardCore.Admin.Drivers;

public sealed class AdminSiteSettingsDisplayDriver : SiteDisplayDriver<AdminSettings>
{
    public const string GroupId = "admin";

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IAuthorizationService _authorizationService;
    private readonly IOptionsUpdateNotifier _optionsUpdateNotifier;

    internal readonly IStringLocalizer S;

    public AdminSiteSettingsDisplayDriver(
        IHttpContextAccessor httpContextAccessor,
        IAuthorizationService authorizationService,
        IOptionsUpdateNotifier optionsUpdateNotifier,
        IStringLocalizer<AdminSiteSettingsDisplayDriver> stringLocalizer)
    {
        _httpContextAccessor = httpContextAccessor;
        _authorizationService = authorizationService;
        _optionsUpdateNotifier = optionsUpdateNotifier;
        S = stringLocalizer;
    }

    protected override string SettingsGroupId
        => GroupId;

    public override async Task<IDisplayResult> EditAsync(ISite site, AdminSettings settings, BuildEditorContext context)
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (!await _authorizationService.AuthorizeAsync(user, AdminPermissions.ManageAdminSettings))
        {
            return null;
        }

        return Combine(
            Initialize<AdminSettingsViewModel, AdminSettings>("AdminSettings_Edit", PopulateViewModel, settings)
                .Location(l => l.Zone("Content", "3").Card(S["Appearance"], "10"))
                .OnGroup(SettingsGroupId),
            Initialize<AdminSettingsViewModel, AdminSettings>("AdminSettings_Edit__Navigation", PopulateViewModel, settings)
                .Location(l => l.Zone("Content", "3").Card(S["Navigation"], "20"))
                .OnGroup(SettingsGroupId),
            Initialize<AdminSettingsViewModel, AdminSettings>("AdminSettings_Edit__Lists", PopulateViewModel, settings)
                .Location(l => l.Zone("Content", "3").Card(S["Lists"], "30"))
                .OnGroup(SettingsGroupId));
    }

    public override async Task<IDisplayResult> UpdateAsync(ISite site, AdminSettings settings, UpdateEditorContext context)
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (!await _authorizationService.AuthorizeAsync(user, AdminPermissions.ManageAdminSettings))
        {
            return null;
        }

        var model = new AdminSettingsViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        if (!context.Updater.ModelState.IsValid)
        {
            return await EditAsync(site, settings, context);
        }

        settings.DisplayThemeToggler = model.DisplayThemeToggler;
        settings.DisplayMenuFilter = model.DisplayMenuFilter;
        settings.DisplayQuickNavigation = model.DisplayQuickNavigation;
        settings.DisplayNewMenu = model.DisplayNewMenu;
        settings.DisplayTitlesInTopbar = model.DisplayTitlesInTopbar;
        settings.ShowBreadcrumb = model.ShowBreadcrumb;
        settings.MenuBehavior = model.MenuBehavior;

        var listLayout = model.ListLayout;
        var actionsLayout = model.ActionsLayout;

        if (settings.ListLayout != listLayout ||
            settings.ActionsLayout != actionsLayout ||
            settings.AllowUserListLayoutSelection != model.AllowUserListLayoutSelection)
        {
            // Refreshes IOptionsMonitor<AdminListOptions> once this shell scope commits.
            _optionsUpdateNotifier.RequestUpdate<AdminListOptions>();
        }

        settings.ListLayout = listLayout;
        settings.ActionsLayout = actionsLayout;
        settings.AllowUserListLayoutSelection = model.AllowUserListLayoutSelection;

        if (settings.SuccessNotificationDismissalMilliseconds != model.SuccessNotificationDismissalMilliseconds)
        {
            // Refreshes IOptionsMonitor<NotifierOptions> once this shell scope commits.
            _optionsUpdateNotifier.RequestUpdate<NotifierOptions>();
        }

        settings.SuccessNotificationDismissalMilliseconds = model.SuccessNotificationDismissalMilliseconds;

        return await EditAsync(site, settings, context);
    }

    private static void PopulateViewModel(AdminSettingsViewModel model, AdminSettings settings)
    {
        model.DisplayThemeToggler = settings.DisplayThemeToggler;
        model.DisplayMenuFilter = settings.DisplayMenuFilter;
        model.DisplayQuickNavigation = settings.DisplayQuickNavigation;
        model.DisplayNewMenu = settings.DisplayNewMenu;
        model.DisplayTitlesInTopbar = settings.DisplayTitlesInTopbar;
        model.ShowBreadcrumb = settings.ShowBreadcrumb;
        model.MenuBehavior = settings.MenuBehavior;
        model.ListLayout = settings.ListLayout;
        model.ActionsLayout = settings.ActionsLayout;
        model.AllowUserListLayoutSelection = settings.AllowUserListLayoutSelection;
        model.SuccessNotificationDismissalMilliseconds = settings.SuccessNotificationDismissalMilliseconds;
    }
}
