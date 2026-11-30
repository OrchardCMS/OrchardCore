namespace OrchardCore.Recipes.Models;

/// <summary>
/// One row of the recipes admin list, and the details of the recipe shown beside it. Its name is the shape type of
/// the shapes built by <see cref="Drivers.RecipeEntryDisplayDriver"/>, so themes override them with
/// <c>RecipeEntry-SummaryAdmin.cshtml</c> and <c>RecipeEntry-DetailAdmin.cshtml</c>.
/// </summary>
public class RecipeEntry
{
    /// <summary>
    /// The name of the recipe file.
    /// </summary>
    public string FileName { get; set; }

    /// <summary>
    /// The unique name of the recipe, used to run it from another recipe.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// The name of the recipe shown in the admin.
    /// </summary>
    public string DisplayName { get; set; }

    public string[] Tags { get; set; }

    public string[] Categories { get; set; }

    public bool IsSetupRecipe { get; set; }

    public string Description { get; set; }

    /// <summary>
    /// The instructions to follow before or after running the recipe, one per item.
    /// </summary>
    public string[] Instructions { get; set; } = [];

    public string Author { get; set; }

    public string Version { get; set; }

    /// <summary>
    /// The website of the recipe, or <see langword="null"/> when it isn't an absolute web address.
    /// </summary>
    public string WebSite { get; set; }

    /// <summary>
    /// The path of the folder holding the recipe file.
    /// </summary>
    public string BasePath { get; set; }

    /// <summary>
    /// The name of the feature or theme shipping the recipe.
    /// </summary>
    public string Feature { get; set; }
}
