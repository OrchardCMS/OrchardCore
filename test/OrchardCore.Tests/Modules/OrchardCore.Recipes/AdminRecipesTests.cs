using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Recipes.Models;
using OrchardCore.Recipes.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.Recipes;

public class AdminRecipesTests
{
    private static readonly IFeatureInfo[] s_features =
    [
        CreateFeature("My.Module", "Areas/My.Module"),
        CreateFeature("My.Module.Samples", "Areas/My.Module"),
    ];

    [Fact]
    public async Task HarvestAsync_RecipesOfSeveralHarvesters_ReturnsTheOnesTheAdminCanRun()
    {
        // Arrange
        IRecipeHarvester[] harvesters =
        [
            CreateHarvester(
                new RecipeDescriptor { Name = "Folder", BasePath = "Areas/My.Module/Recipes" },
                new RecipeDescriptor { Name = "Setup", BasePath = "Areas/My.Module/Recipes", IsSetupRecipe = true },
                new RecipeDescriptor { Name = "Hidden", BasePath = "Areas/My.Module/Recipes", Tags = ["Hidden"] },
                new RecipeDescriptor { Name = "UnavailableExtension", BasePath = "Areas/Other.Module/Recipes" }),
            CreateHarvester(
                new RecipeDescriptor { Name = "Registered", BasePath = "Areas/My.Module/Recipes/Samples", FeatureId = "My.Module.Samples" },
                new RecipeDescriptor { Name = "UnavailableFeature", BasePath = "Areas/My.Module/Recipes/Samples", FeatureId = "Other.Module" }),
        ];

        // Act
        var recipes = await AdminRecipes.HarvestAsync(harvesters, s_features);

        // Assert
        Assert.Equal(["Folder", "Registered"], recipes.Select(recipe => recipe.Name));
    }

    [Fact]
    public async Task HarvestAsync_RecipeRegisteredFromAnotherExtension_IsReturned()
    {
        // Arrange
        var harvester = CreateHarvester(new RecipeDescriptor { Name = "Theme", BasePath = "Areas/Other.Theme/Recipes/Samples", FeatureId = "My.Module" });

        // Act
        var recipes = await AdminRecipes.HarvestAsync([harvester], s_features);

        // Assert
        Assert.Equal("Theme", Assert.Single(recipes).Name);
    }

    [Theory]
    [InlineData("My.Module.Samples", "Areas/My.Module/Recipes/Samples", "My.Module.Samples")]
    [InlineData("My.Module.Samples", "Areas/Other.Theme/Recipes/Samples", "My.Module.Samples")]
    [InlineData("Other.Module", "Areas/My.Module/Recipes/Samples", null)]
    [InlineData(null, "Areas/My.Module/Recipes", "My.Module")]
    [InlineData(null, "Areas/Other.Module/Recipes", null)]
    [InlineData(null, null, null)]
    public void FindFeature_Recipe_ReturnsTheFeatureProvidingIt(string featureId, string basePath, string expectedFeatureId)
    {
        // Act
        var feature = AdminRecipes.FindFeature(new RecipeDescriptor { FeatureId = featureId, BasePath = basePath }, s_features);

        // Assert
        Assert.Equal(expectedFeatureId, feature?.Id);
    }

    private static IRecipeHarvester CreateHarvester(params RecipeDescriptor[] recipes)
    {
        var harvester = new Mock<IRecipeHarvester>();
        harvester.Setup(h => h.HarvestRecipesAsync()).ReturnsAsync(recipes);

        return harvester.Object;
    }

    private static IFeatureInfo CreateFeature(string id, string subPath)
    {
        var extension = new Mock<IExtensionInfo>();
        extension.Setup(e => e.SubPath).Returns(subPath);

        var feature = new Mock<IFeatureInfo>();
        feature.Setup(f => f.Id).Returns(id);
        feature.Setup(f => f.Extension).Returns(extension.Object);

        return feature.Object;
    }
}
