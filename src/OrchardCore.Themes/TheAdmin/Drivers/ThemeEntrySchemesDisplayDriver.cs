using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Theming;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Environment.Extensions;
using OrchardCore.Themes.Models;

namespace OrchardCore.Themes.TheAdmin.Drivers;

/// <summary>
/// Adds a "Schemes" button to the cards of TheAdmin and of the themes built on it on Design > Themes, as the schemes
/// style them all.
/// </summary>
internal sealed class ThemeEntrySchemesDisplayDriver : DisplayDriver<ThemeEntry>
{
    private readonly IAuthorizationService _authorizationService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IThemeManager _themeManager;
    private readonly IExtensionManager _extensionManager;

    public ThemeEntrySchemesDisplayDriver(
        IAuthorizationService authorizationService,
        IHttpContextAccessor httpContextAccessor,
        IThemeManager themeManager,
        IExtensionManager extensionManager)
    {
        _authorizationService = authorizationService;
        _httpContextAccessor = httpContextAccessor;
        _themeManager = themeManager;
        _extensionManager = extensionManager;
    }

    public override IDisplayResult Display(ThemeEntry model, BuildDisplayContext context)
    {
        if (model.Extension is null || !IsTheAdminOrBuiltOnIt(model.Extension.Id))
        {
            return null;
        }

        // The button and the schemes screens are shapes of TheAdmin: they exist only while the theme of the page is
        // TheAdmin or a theme built on it. With another admin theme, e.g. TheOldAdmin, rendering them would throw.
        return View("ThemeEntrySchemesButton", model)
            .RenderWhen(async () => await _themeManager.GetThemeAsync() is { } theme
                && IsTheAdminOrBuiltOnIt(theme.Id)
                && _httpContextAccessor.HttpContext?.User is { } user
                && await _authorizationService.AuthorizeAsync(user, Permissions.ApplyTheme))
            .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "FooterEnd:4");
    }

    // The dependencies of a theme include its base themes, at any depth.
    private bool IsTheAdminOrBuiltOnIt(string themeId)
    {
        return string.Equals(themeId, TheAdminConstants.ThemeId, StringComparison.OrdinalIgnoreCase)
            || _extensionManager.GetFeatureDependencies(themeId).Any(feature => string.Equals(feature.Id, TheAdminConstants.ThemeId, StringComparison.OrdinalIgnoreCase));
    }
}
