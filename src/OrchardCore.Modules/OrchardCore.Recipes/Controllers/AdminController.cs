using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;
using OrchardCore.Modules;
using OrchardCore.Recipes.Models;
using OrchardCore.Recipes.Services;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.Recipes.ViewModels;

namespace OrchardCore.Recipes.Controllers;

[Admin("Recipes/{action}", "Recipes{action}")]
public sealed class AdminController : Controller
{
    private readonly IShellHost _shellHost;
    private readonly ShellSettings _shellSettings;
    private readonly IShellFeaturesManager _shellFeaturesManager;
    private readonly IAuthorizationService _authorizationService;
    private readonly IEnumerable<IRecipeHarvester> _recipeHarvesters;
    private readonly IRecipeExecutor _recipeExecutor;
    private readonly IEnumerable<IRecipeEnvironmentProvider> _environmentProviders;
    private readonly INotifier _notifier;
    private readonly ILogger _logger;

    internal readonly IHtmlLocalizer H;
    internal readonly IStringLocalizer S;

    public AdminController(
        IShellHost shellHost,
        ShellSettings shellSettings,
        IShellFeaturesManager shellFeaturesManager,
        IAuthorizationService authorizationService,
        IEnumerable<IRecipeHarvester> recipeHarvesters,
        IRecipeExecutor recipeExecutor,
        IEnumerable<IRecipeEnvironmentProvider> environmentProviders,
        INotifier notifier,
        ILogger<AdminController> logger,
        IHtmlLocalizer<AdminController> htmlLocalizer,
        IStringLocalizer<AdminController> stringLocalizer)
    {
        _shellHost = shellHost;
        _shellSettings = shellSettings;
        _shellFeaturesManager = shellFeaturesManager;
        _authorizationService = authorizationService;
        _recipeHarvesters = recipeHarvesters;
        _recipeExecutor = recipeExecutor;
        _environmentProviders = environmentProviders;
        _notifier = notifier;
        _logger = logger;
        H = htmlLocalizer;
        S = stringLocalizer;
    }

    [Admin("Recipes", "Recipes")]
    public async Task<ActionResult> Index(
        [FromServices] IShapeFactory shapeFactory)
    {
        if (!await _authorizationService.AuthorizeAsync(User, RecipePermissions.ManageRecipes))
        {
            return Forbid();
        }

        var features = await _shellFeaturesManager.GetAvailableFeaturesAsync();
        var recipes = await GetRecipesAsync(features);

        var entries = recipes.Select(recipe => CreateEntry(recipe, features)).ToArray();

        var model = new RecipesIndexViewModel();

        // The groups share one layout, so the page offers it once, beside its search bar, and its lists do not
        // carry a selector of their own.
        model.LayoutSelector = await shapeFactory.CreateAsync(AdminListConstants.LayoutSelectorShapeType, Arguments.From(new
        {
            ListName = RecipesAdminList.Name,
        }));

        // The page keeps one list per feature, and every list follows the configured layout.
        foreach (var group in entries.GroupBy(entry => entry.Feature).OrderBy(group => group.Key))
        {
            model.Groups.Add(new RecipeGroupViewModel
            {
                Feature = group.Key,
                FilterValue = group.Key + " " + string.Join(' ', group.Select(entry => entry.DisplayName)),
                List = new AdminListContext<RecipeEntry>
                {
                    Source = group.OrderBy(entry => entry.DisplayName).ToArray(),
                    ShowLayoutSelector = false,
                },
            });
        }

        return View(model);
    }

    /// <summary>
    /// Renders the details of a recipe, shown beside the list when the recipe is selected.
    /// </summary>
    public async Task<IActionResult> Details(
        string basePath,
        string fileName,
        [FromServices] IDisplayManager<RecipeEntry> displayManager,
        [FromServices] IUpdateModelAccessor updateModelAccessor)
    {
        if (!await _authorizationService.AuthorizeAsync(User, RecipePermissions.ManageRecipes))
        {
            return Forbid();
        }

        var features = await _shellFeaturesManager.GetAvailableFeaturesAsync();
        var recipe = (await GetRecipesAsync(features)).FirstOrDefault(recipe => recipe.RecipeFileInfo.Name == fileName && recipe.BasePath == basePath);

        if (recipe == null)
        {
            return NotFound();
        }

        var shape = await displayManager.BuildDisplayAsync(CreateEntry(recipe, features), updateModelAccessor.ModelUpdater, OrchardCoreConstants.DisplayType.DetailAdmin);

        // A partial view renders the details without the layout, and doesn't consume the pending notifications.
        return PartialView("RecipeDetails", shape);
    }

    internal static RecipeEntry CreateEntry(RecipeDescriptor recipe, IEnumerable<IFeatureInfo> features)
    {
        return new RecipeEntry
        {
            Name = recipe.Name,
            DisplayName = recipe.DisplayName,
            FileName = recipe.RecipeFileInfo.Name,
            BasePath = recipe.BasePath,
            Tags = recipe.Tags,
            Categories = recipe.Categories,
            IsSetupRecipe = recipe.IsSetupRecipe,
            Feature = features.FirstOrDefault(f => recipe.BasePath.Contains(f.Extension.SubPath))?.Name ?? "Application",
            Description = recipe.Description,
            Instructions = recipe.Instructions?.Where(instruction => !string.IsNullOrWhiteSpace(instruction)).ToArray() ?? [],
            Author = recipe.Author,
            Version = recipe.Version,

            // Only an absolute web address is rendered as a link, so a recipe can't run a script from the admin.
            WebSite = Uri.TryCreate(recipe.WebSite, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
                ? uri.AbsoluteUri
                : null,
        };
    }

    [HttpPost]
    public async Task<ActionResult> Execute(string basePath, string fileName)
    {
        if (!await _authorizationService.AuthorizeAsync(User, RecipePermissions.ManageRecipes))
        {
            return Forbid();
        }

        var features = await _shellFeaturesManager.GetAvailableFeaturesAsync();
        var recipes = await GetRecipesAsync(features);

        var recipe = recipes.FirstOrDefault(c => c.RecipeFileInfo.Name == fileName && c.BasePath == basePath);

        if (recipe == null)
        {
            await _notifier.ErrorAsync(H["Recipe was not found."]);
            return RedirectToAction(nameof(Index));
        }

        var environment = new Dictionary<string, object>();
        await _environmentProviders.OrderBy(x => x.Order).InvokeAsync((provider, env) => provider.PopulateEnvironmentAsync(env), environment, _logger);

        try
        {
            var executionId = Guid.NewGuid().ToString("n");

            await _recipeExecutor.ExecuteAsync(executionId, recipe, environment, CancellationToken.None);

            await _shellHost.ReleaseShellContextAsync(_shellSettings);

            await _notifier.SuccessAsync(H["The recipe '{0}' has been run successfully.", recipe.DisplayName]);
        }
        catch (RecipeExecutionException e)
        {
            _logger.LogError(e, "Unable to import a recipe file.");

            await _notifier.ErrorAsync(H["The recipe '{0}' failed to run due to the following errors: {1}", recipe.DisplayName, string.Join(' ', e.StepResult.Errors)]);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Unable to import a recipe file.");

            await _notifier.ErrorAsync(H["Unexpected error occurred while running the '{0}' recipe.", recipe.DisplayName]);
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<IEnumerable<RecipeDescriptor>> GetRecipesAsync(IEnumerable<IFeatureInfo> features)
    {
        var recipeCollections = await Task.WhenAll(_recipeHarvesters.Select(x => x.HarvestRecipesAsync()));
        var recipes = recipeCollections.SelectMany(x => x)
            .Where(r => !r.IsSetupRecipe &&
                (r.Tags == null || !r.Tags.Contains("hidden", StringComparer.InvariantCultureIgnoreCase)) &&
                features.Any(f => r.BasePath != null && f.Extension?.SubPath != null && r.BasePath.Contains(f.Extension.SubPath, StringComparison.OrdinalIgnoreCase)));

        return recipes;
    }
}
