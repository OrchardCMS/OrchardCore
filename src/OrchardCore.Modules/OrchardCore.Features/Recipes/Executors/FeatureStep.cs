using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using OrchardCore.Environment.Shell;
using OrchardCore.Recipes.Models;
using OrchardCore.Recipes.Services;

namespace OrchardCore.Features.Recipes.Executors;

/// <summary>
/// This recipe step enables or disables a set of features.
/// </summary>
/// <remarks>
/// A feature id that is not installed is skipped. The recipe still succeeds, and a warning that names the feature and the recipe is logged.
/// </remarks>
public sealed class FeatureStep : NamedRecipeStepHandler
{
    private readonly IShellFeaturesManager _shellFeaturesManager;
    private readonly ILogger _logger;

    public FeatureStep(
        IShellFeaturesManager shellFeaturesManager,
        ILogger<FeatureStep> logger)
        : base("Feature")
    {
        _shellFeaturesManager = shellFeaturesManager;
        _logger = logger;
    }

    protected override async Task HandleAsync(RecipeExecutionContext context)
    {
        var step = context.Step.ToObject<FeatureStepModel>();

        var features = (await _shellFeaturesManager.GetAvailableFeaturesAsync()).ToArray();
        var availableIds = new HashSet<string>(features.Select(feature => feature.Id), StringComparer.Ordinal);
        var recipeName = ResolveRecipeName(context);

        // An unknown id is skipped so a recipe shared by applications that do not all include the same modules still succeeds.
        WarnForUnknownFeatures(step.Enable, availableIds, recipeName, enabling: true);
        WarnForUnknownFeatures(step.Disable, availableIds, recipeName, enabling: false);

        var featuresToDisable = features.Where(x => step.Disable?.Contains(x.Id) == true).ToArray();
        var featuresToEnable = features.Where(x => step.Enable?.Contains(x.Id) == true).ToArray();

        if (featuresToDisable.Length > 0 || featuresToEnable.Length > 0)
        {
            await _shellFeaturesManager.UpdateFeaturesAsync(featuresToDisable, featuresToEnable, true);
        }
    }

    private void WarnForUnknownFeatures(string[] featureIds, HashSet<string> availableIds, string recipeName, bool enabling)
    {
        if (featureIds == null || featureIds.Length == 0 || !_logger.IsEnabled(LogLevel.Warning))
        {
            return;
        }

        foreach (var featureId in featureIds.Distinct(StringComparer.Ordinal))
        {
            if (string.IsNullOrEmpty(featureId) || availableIds.Contains(featureId))
            {
                continue;
            }

            if (enabling)
            {
                _logger.LogWarning("The feature '{FeatureId}' in recipe '{RecipeName}' does not exist and was not enabled.", featureId, recipeName);
            }
            else
            {
                _logger.LogWarning("The feature '{FeatureId}' in recipe '{RecipeName}' does not exist and was not disabled.", featureId, recipeName);
            }
        }
    }

    /// <summary>
    /// Resolves the recipe name written in the unknown-feature warning.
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

    private sealed class FeatureStepModel
    {
        public string Name { get; set; }
        public string[] Disable { get; set; }
        public string[] Enable { get; set; }
    }
}
