using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;
using OrchardCore.Jobs;
using OrchardCore.Jobs.Models;
using OrchardCore.Modules;
using OrchardCore.Recipes.Jobs;
using OrchardCore.Recipes.Models;
using OrchardCore.Recipes.Services;
using OrchardCore.DisplayManagement;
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
    private readonly IEnumerable<IJobManager> _jobManagers;
    private readonly JobOptions _jobOptions;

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
        IEnumerable<IJobManager> jobManagers,
        IOptions<JobOptions> jobOptions,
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

        // The Jobs feature is optional: without it, no job manager is registered.
        _jobManagers = jobManagers;
        _jobOptions = jobOptions.Value;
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
            Feature = GetFeature(recipe, features)?.Name ?? "Application",
            Description = recipe.Description,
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

        // With the Jobs feature, the recipe runs in the background: a long recipe doesn't make the request wait, a
        // recipe that is already running is not started again, and its run tells how it went.
        if (_jobManagers.LastOrDefault() is { } jobManager && _jobOptions.Find(RecipeExecutionJob.Name) is not null)
        {
            var run = await jobManager.EnqueueAsync<RecipeExecutionJob>(new RecipeExecutionJobParameters { BasePath = basePath, FileName = fileName }, request =>
            {
                request.Title = recipe.DisplayName;
                request.Trigger = JobTriggers.Manual;
                request.DeduplicationKey = $"{basePath}/{fileName}";

                // As in the request, the recipe is run by the user who asked for it.
                request.RunAsUser = true;
            });

            await _notifier.SuccessAsync(H["The recipe '{0}' runs in the background. <a href=\"{1}\">View its run</a>.", recipe.DisplayName, Url.Action("Details", "JobRun", new { area = "OrchardCore.Jobs", runId = run.RunId })]);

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

            await _notifier.ErrorAsync(H["An unexpected error occurred while running the '{0}' recipe.", recipe.DisplayName]);
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<IEnumerable<RecipeDescriptor>> GetRecipesAsync(IEnumerable<IFeatureInfo> features)
    {
        var recipeCollections = await Task.WhenAll(_recipeHarvesters.Select(x => x.HarvestRecipesAsync()));
        var recipes = recipeCollections.SelectMany(x => x)
            .Where(r => !r.IsSetupRecipe &&
                (r.Tags == null || !r.Tags.Contains("hidden", StringComparer.InvariantCultureIgnoreCase)) &&

                // A registered recipe is only harvested while the feature registering it is enabled.
                (r.FeatureId != null || features.Any(f => IsInExtension(r, f))));

        return recipes;
    }

    private static IFeatureInfo GetFeature(RecipeDescriptor recipe, IEnumerable<IFeatureInfo> features)
    {
        if (recipe.FeatureId != null)
        {
            return features.FirstOrDefault(f => f.Id == recipe.FeatureId);
        }

        return features.FirstOrDefault(f => IsInExtension(recipe, f));
    }

    private static bool IsInExtension(RecipeDescriptor recipe, IFeatureInfo feature)
        => recipe.BasePath != null &&
            feature.Extension?.SubPath != null &&
            recipe.BasePath.Contains(feature.Extension.SubPath, StringComparison.OrdinalIgnoreCase);
}
