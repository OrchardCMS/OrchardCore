using Microsoft.Extensions.FileProviders;
using OrchardCore.BackgroundTasks;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Builders;
using OrchardCore.Recipes.Models;
using OrchardCore.Recipes.Services;
using OrchardCore.Setup.Services;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.Modules.OrchardCore.Recipes;

public class RecipeRegistrationTests
{
    private const string DefaultRecipesFeatureId = "OrchardCore.Recipes.Default";

    [Fact]
    public async Task HarvestRecipesAsync_RegisteredRecipes_DependOnTheEnabledFeatures()
    {
        // Arrange
        using var context = new SiteContext();
        await context.InitializeAsync();

        // Act
        var recipes = await HarvestRecipesAsync(context);

        // Assert
        // The Blog recipe enables the Menu and Media features, but not the Admin Dashboard one.
        Assert.Equal("OrchardCore.Menu", Assert.Single(recipes, recipe => recipe.Name == "MenuAddPermissions").FeatureId);
        Assert.Equal("OrchardCore.Media", Assert.Single(recipes, recipe => recipe.Name == "MediaApiPkce").FeatureId);
        Assert.DoesNotContain(recipes, recipe => recipe.Name == "dashboard-widgets-samples");

        // The Default tenant recipes are not available to the other tenants.
        Assert.DoesNotContain(recipes, recipe => recipe.Name == "SaaS");

        // The recipes found in a 'Recipes' folder are still available.
        Assert.Contains(recipes, recipe => recipe.Name == "Blog" && recipe.FeatureId is null);

        // Act
        await context.UsingTenantScopeAsync(async scope =>
        {
            var shellFeaturesManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            var features = await shellFeaturesManager.GetAvailableFeaturesAsync();

            await shellFeaturesManager.EnableFeaturesAsync(features.Where(feature => feature.Id == "OrchardCore.AdminDashboard"), force: true);
        });

        recipes = await HarvestRecipesAsync(context);

        // Assert
        Assert.Equal("OrchardCore.AdminDashboard", Assert.Single(recipes, recipe => recipe.Name == "dashboard-widgets-samples").FeatureId);
    }

    [Fact]
    public async Task HarvestRecipesAsync_RegisteredRecipe_ResolvesItsFileFromTheModule()
    {
        // Arrange
        using var context = new SiteContext();
        await context.InitializeAsync();

        // Act
        var recipes = await HarvestRecipesAsync(context);

        // Assert
        var recipe = Assert.Single(recipes, recipe => recipe.Name == "MenuAddPermissions");
        Assert.Equal("Areas/OrchardCore.Menu/Recipes/Permissions", recipe.BasePath);
        Assert.Equal("menu.add-permissions.recipe.json", recipe.RecipeFileInfo.Name);
        Assert.True(recipe.RecipeFileInfo.Exists);
    }

    [Fact]
    public async Task GetSetupRecipesAsync_SaasRecipe_IsOnlyAvailableToTheDefaultTenant()
    {
        // Act
        var defaultTenantRecipes = await GetSetupRecipesAsync(ShellSettings.DefaultShellName);
        var otherTenantRecipes = await GetSetupRecipesAsync("OtherTenant");

        // Assert
        Assert.Contains(defaultTenantRecipes, recipe => recipe.Name == "SaaS" && recipe.FeatureId == DefaultRecipesFeatureId);
        Assert.DoesNotContain(otherTenantRecipes, recipe => recipe.Name == "SaaS");

        // The other setup recipes are available to every tenant.
        Assert.Contains(defaultTenantRecipes, recipe => recipe.Name == "Blog");
        Assert.Contains(otherTenantRecipes, recipe => recipe.Name == "Blog");
    }

    [Fact]
    public void GetFeatures_DefaultRecipesFeature_IsOnlyASetupFeatureOfTheDefaultTenant()
    {
        // Arrange
        var extensionManager = SiteContext.Site.Services.GetRequiredService<IExtensionManager>();

        // Act
        var feature = Assert.Single(extensionManager.GetFeatures(), feature => feature.Id == DefaultRecipesFeatureId);
        var dependentFeatures = extensionManager.GetDependentFeatures(DefaultRecipesFeatureId);

        // Assert
        // The Tenants module lists the setup recipes of the running Default tenant, where this feature must never be
        // enabled. Otherwise, the SaaS recipe would be offered to the other tenants.
        Assert.True(feature.DefaultTenantOnly);
        Assert.True(feature.EnabledByDependencyOnly);
        Assert.DoesNotContain(dependentFeatures, dependentFeature => dependentFeature.Id != DefaultRecipesFeatureId);
    }

    [Fact]
    public async Task RecipesStep_RegisteredRecipe_CanBeExecutedByName()
    {
        // Arrange
        using var context = new SiteContext();
        await context.InitializeAsync();

        // Act
        // The 'recipes' step fails with a 'No recipe named' error if the registered recipe is not found.
        var exception = await ExecuteStepsAsync(context, """{ "name": "recipes", "Values": [ { "executionid": "test", "name": "MenuAddPermissions" } ] }""");

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public async Task RecipesStep_RecipeOfDisabledFeature_NeedsTheFeatureToBeEnabledBefore()
    {
        // Arrange
        const string recipesStep = """{ "name": "recipes", "Values": [ { "executionid": "test", "name": "dashboard-widgets-samples" } ] }""";

        using var context = new SiteContext();
        await context.InitializeAsync();

        // Act
        var disabledException = await ExecuteStepsAsync(context, recipesStep);
        var enabledException = await ExecuteStepsAsync(context, """{ "name": "feature", "enable": [ "OrchardCore.AdminDashboard" ] }, """ + recipesStep);

        // Assert
        Assert.IsType<RecipeExecutionException>(disabledException);
        Assert.Null(enabledException);
    }

    private static async Task<Exception> ExecuteStepsAsync(SiteContext context, string steps)
    {
        Exception exception = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var recipeExecutor = scope.ServiceProvider.GetRequiredService<IRecipeExecutor>();

            var recipe = new RecipeDescriptor
            {
                Name = "RunRegisteredRecipe",
                FileProvider = new NullFileProvider(),
                BasePath = string.Empty,
                RecipeFileInfo = new InMemoryFileInfo(
                    "run-registered.recipe.json",
                    $$"""{ "name": "RunRegisteredRecipe", "steps": [ {{steps}} ] }"""),
            };

            exception = await Record.ExceptionAsync(() =>
                recipeExecutor.ExecuteAsync(Guid.NewGuid().ToString("n"), recipe, new Dictionary<string, object>(), CancellationToken.None));
        });

        return exception;
    }

    private static async Task<IEnumerable<RecipeDescriptor>> GetSetupRecipesAsync(string tenantName)
    {
        using var shellSettings = SiteContext.ShellSettingsManager
            .CreateDefaultSettings()
            .AsUninitialized()
            .AsDisposable();

        shellSettings.Name = tenantName;

        // The setup shell of the tenant, as built for its setup screen.
        var shellContextFactory = SiteContext.Site.Services.GetRequiredService<IShellContextFactory>();
        await using var shellContext = (await shellContextFactory.CreateSetupContextAsync(shellSettings)).WithSharedSettings();

        IEnumerable<RecipeDescriptor> recipes = null;

        await (await shellContext.CreateScopeAsync()).UsingServiceScopeAsync(async scope =>
            recipes = await scope.ServiceProvider.GetRequiredService<ISetupService>().GetSetupRecipesAsync());

        return recipes;
    }

    private static async Task<RecipeDescriptor[]> HarvestRecipesAsync(SiteContext context)
    {
        RecipeDescriptor[] recipes = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var recipeHarvesters = scope.ServiceProvider.GetRequiredService<IEnumerable<IRecipeHarvester>>();
            var recipeCollections = await Task.WhenAll(recipeHarvesters.Select(harvester => harvester.HarvestRecipesAsync()));

            recipes = recipeCollections.SelectMany(recipe => recipe).ToArray();
        });

        return recipes;
    }

    private sealed class InMemoryFileInfo : IFileInfo
    {
        private readonly byte[] _content;

        public InMemoryFileInfo(string name, string content)
        {
            Name = name;
            _content = Encoding.UTF8.GetBytes(content);
        }

        public bool Exists => true;

        public long Length => _content.Length;

        public string PhysicalPath => null;

        public string Name { get; }

        public DateTimeOffset LastModified => DateTimeOffset.UtcNow;

        public bool IsDirectory => false;

        public Stream CreateReadStream() => new MemoryStream(_content);
    }
}
