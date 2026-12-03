using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Theming;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Environment.Extensions;
using OrchardCore.Themes.Models;

namespace OrchardCore.Themes.TheAdmin.Drivers;

/// <summary>
/// Adds a "Schemes" button to the card of TheAdmin on Design > Themes. An admin theme built on TheAdmin
/// (<see cref="ThemeEntry.BaseTheme"/>) that uses the schemes can add the same button to its own card with a driver of
/// its own that renders the <c>ThemeEntrySchemesButton</c> shape.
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
        if (!string.Equals(model.Extension?.Id, TheAdminConstants.ThemeId, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return View("ThemeEntrySchemesButton", model)
            .RenderWhen(async () => await HasTheShapesOfTheAdminAsync()
                && _httpContextAccessor.HttpContext?.User is { } user
                && await _authorizationService.AuthorizeAsync(user, Permissions.ApplyTheme))
            .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "FooterEnd:4");
    }

    // The button and the schemes screens are shapes of TheAdmin: they exist only while the theme of the page is TheAdmin
    // or a theme built on it. With another admin theme, e.g. TheOldAdmin, rendering them would throw.
    private async Task<bool> HasTheShapesOfTheAdminAsync()
    {
        var theme = await _themeManager.GetThemeAsync();

        return theme is not null
            && (string.Equals(theme.Id, TheAdminConstants.ThemeId, StringComparison.OrdinalIgnoreCase)
                || _extensionManager.GetFeatureDependencies(theme.Id).Any(feature => string.Equals(feature.Id, TheAdminConstants.ThemeId, StringComparison.OrdinalIgnoreCase)));
    }
}
