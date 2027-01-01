using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Recipes.Models;

namespace OrchardCore.Recipes.Services;

/// <summary>
/// Selects the recipes that can be run from the admin, in the request or as a job.
/// </summary>
internal static class AdminRecipes
{
    /// <summary>
    /// Harvests the recipes the admin can run: the recipes of an available feature that are neither setup recipes nor hidden.
    /// </summary>
    /// <param name="recipeHarvesters">The harvesters finding the recipes of the tenant.</param>
    /// <param name="features">The features available to the tenant.</param>
    public static async Task<IEnumerable<RecipeDescriptor>> HarvestAsync(IEnumerable<IRecipeHarvester> recipeHarvesters, IEnumerable<IFeatureInfo> features)
    {
        var recipeCollections = await Task.WhenAll(recipeHarvesters.Select(harvester => harvester.HarvestRecipesAsync()));

        return recipeCollections.SelectMany(recipes => recipes)
            .Where(recipe => !recipe.IsSetupRecipe &&
                (recipe.Tags == null || !recipe.Tags.Contains("hidden", StringComparer.InvariantCultureIgnoreCase)) &&
                FindFeature(recipe, features) != null);
    }

    /// <summary>
    /// Finds the feature a recipe belongs to: the one that registered it or, for a recipe found in a <c>Recipes</c>
    /// folder, a feature of the extension holding the file.
    /// </summary>
    /// <param name="recipe">The recipe.</param>
    /// <param name="features">The features available to the tenant.</param>
    /// <returns>The feature, or <see langword="null"/> when none of the given features provides the recipe.</returns>
    public static IFeatureInfo FindFeature(RecipeDescriptor recipe, IEnumerable<IFeatureInfo> features)
        => recipe.FeatureId != null
            ? features.FirstOrDefault(feature => feature.Id == recipe.FeatureId)
            : features.FirstOrDefault(feature =>
                recipe.BasePath != null &&
                feature.Extension?.SubPath != null &&
                recipe.BasePath.Contains(feature.Extension.SubPath, StringComparison.OrdinalIgnoreCase));
}
