using OrchardCore.Recipes.Models;

namespace OrchardCore.Recipes.Services;

/// <summary>
/// An implementation of this interface will be used every time a recipe step is processed.
/// Each implementation is responsible for processing only the steps that it targets.
/// </summary>
public interface IRecipeStepHandler
{
    /// <summary>
    /// Processes a recipe step.
    /// </summary>
    /// <param name="context">The context object representing the processed step.</param>
    /// <remarks>
    /// Set <see cref="RecipeExecutionContext.IsHandled"/> when this handler processes the step.
    /// <see cref="NamedRecipeStepHandler"/> does this when the step name matches.
    /// A step that no handler marks as handled is skipped, and a warning that names the step and the recipe is logged.
    /// </remarks>
    Task ExecuteAsync(RecipeExecutionContext context);
}
