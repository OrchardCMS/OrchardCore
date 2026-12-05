using System.Text.Json.Nodes;

namespace OrchardCore.Recipes.Models;

public class RecipeExecutionContext
{
    public string ExecutionId { get; set; }

    public object Environment { get; set; }

    public string Name { get; set; }

    public JsonObject Step { get; set; }

    public RecipeDescriptor RecipeDescriptor { get; set; }

    public IEnumerable<RecipeDescriptor> InnerRecipes { get; set; }

    public IList<string> Errors { get; } = [];

    /// <summary>
    /// Gets or sets whether a recipe step handler processed this step.
    /// </summary>
    /// <remarks>
    /// <see cref="OrchardCore.Recipes.Services.NamedRecipeStepHandler"/> sets this when the step name matches.
    /// A handler that implements <see cref="OrchardCore.Recipes.Services.IRecipeStepHandler"/> directly sets this when it processes the step.
    /// A step that no handler marks as handled is skipped, and a warning that names the step and the recipe is logged. The recipe still succeeds.
    /// </remarks>
    public bool IsHandled { get; set; }
}
