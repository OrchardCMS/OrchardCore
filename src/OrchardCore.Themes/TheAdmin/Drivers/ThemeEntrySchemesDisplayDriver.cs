using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Theming;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Environment.Extensions;
using OrchardCore.Themes.Models;

namespace OrchardCore.Themes.TheAdmin.Drivers;

/// <summary>
/// Adds a "Schemes" button to the card of TheAdmin, and to the card of each admin theme built on it, on Design > Themes,
/// while TheAdmin or a theme built on it is the theme of the page: the schemes style TheAdmin and the themes built on it,
/// and the shapes of a theme, the button's included, are only there while it, or a theme built on it, is in use.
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
        => View("ThemeEntrySchemesButton", model)
            .RenderWhen(async () => model.Extension is not null
                && IsTheAdminOrBuiltOnIt(model.Extension.Id)
                && IsTheAdminOrBuiltOnIt((await _themeManager.GetThemeAsync())?.Id)
                && _httpContextAccessor.HttpContext?.User is { } user
                && await _authorizationService.AuthorizeAsync(user, Permissions.ApplyTheme))
            .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "FooterEnd:4");

    private bool IsTheAdminOrBuiltOnIt(string themeId)
        => themeId is not null
            && (string.Equals(themeId, TheAdminConstants.ThemeId, StringComparison.OrdinalIgnoreCase)
                || _extensionManager.GetFeatureDependencies(themeId).Any(feature => string.Equals(feature.Id, TheAdminConstants.ThemeId, StringComparison.OrdinalIgnoreCase)));
}
