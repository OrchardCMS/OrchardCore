using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement.Extensions;
using OrchardCore.Environment.Extensions;
using OrchardCore.Recipes.Models;
using OrchardCore.Recipes.Services;
using OrchardCore.Themes.Services;

namespace OrchardCore.Themes.Recipes;

/// <summary>
/// This recipe step defines the site and admin current themes.
/// </summary>
/// <remarks>
/// A theme that is not installed is not saved. The current theme is left as it is, the recipe still succeeds, and a warning that names the theme and the recipe is logged.
/// </remarks>
public sealed class ThemesStep : NamedRecipeStepHandler
{
    private readonly ISiteThemeService _siteThemeService;
    private readonly IAdminThemeService _adminThemeService;
    private readonly IExtensionManager _extensionManager;
    private readonly ILogger _logger;

    public ThemesStep(
        ISiteThemeService siteThemeService,
        IAdminThemeService adminThemeService,
        IExtensionManager extensionManager,
        ILogger<ThemesStep> logger)
        : base("Themes")
    {
        _adminThemeService = adminThemeService;
        _siteThemeService = siteThemeService;
        _extensionManager = extensionManager;
        _logger = logger;
    }

    protected override async Task HandleAsync(RecipeExecutionContext context)
    {
        var model = context.Step.ToObject<ThemeStepModel>();
        var recipeName = ResolveRecipeName(context);

        if (!string.IsNullOrEmpty(model.Site))
        {
            if (IsInstalledTheme(model.Site))
            {
                await _siteThemeService.SetSiteThemeAsync(model.Site);
            }
            else
            {
                LogUnknownTheme(model.Site, recipeName, site: true);
            }
        }

        if (!string.IsNullOrEmpty(model.Admin))
        {
            if (IsInstalledTheme(model.Admin))
            {
                await _adminThemeService.SetAdminThemeAsync(model.Admin);
            }
            else
            {
                LogUnknownTheme(model.Admin, recipeName, site: false);
            }
        }
    }

    private bool IsInstalledTheme(string themeId)
    {
        var extension = _extensionManager.GetExtension(themeId);

        return extension != null && extension.Exists && extension.Manifest?.IsTheme() == true;
    }

    private void LogUnknownTheme(string themeId, string recipeName, bool site)
    {
        if (!_logger.IsEnabled(LogLevel.Warning))
        {
            return;
        }

        if (site)
        {
            _logger.LogWarning("The site theme '{ThemeId}' in recipe '{RecipeName}' does not exist and was not set.", themeId, recipeName);
        }
        else
        {
            _logger.LogWarning("The admin theme '{ThemeId}' in recipe '{RecipeName}' does not exist and was not set.", themeId, recipeName);
        }
    }

    /// <summary>
    /// Resolves the recipe name written in the unknown-theme warning.
    /// </summary>
    /// <remarks>
    /// A recipe run from the admin has its name on the descriptor. A deployment import builds the descriptor
    /// without one, so the warning uses the recipe file name.
    /// </remarks>
    private static string ResolveRecipeName(RecipeExecutionContext context)
    {
        var descriptor = context.RecipeDescriptor;

        if (!string.IsNullOrWhiteSpace(descriptor?.Name))
        {
            return descriptor.Name;
        }

        if (!string.IsNullOrWhiteSpace(descriptor?.RecipeFileInfo?.Name))
        {
            return descriptor.RecipeFileInfo.Name;
        }

        return string.Empty;
    }
}

public sealed class ThemeStepModel
{
    public string Site { get; set; }
    public string Admin { get; set; }
}
