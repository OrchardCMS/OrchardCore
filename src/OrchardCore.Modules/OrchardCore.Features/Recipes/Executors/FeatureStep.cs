using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Shell;
using OrchardCore.Recipes.Models;
using OrchardCore.Recipes.Services;

namespace OrchardCore.Features.Recipes.Executors;

/// <summary>
/// This recipe step enables or disables a set of features.
/// </summary>
/// <remarks>
/// A feature id that is not installed is skipped. The recipe still succeeds, and a warning that names the feature and the recipe is logged.
/// A feature that is installed but not available on the tenant, for example one limited to the default tenant, is skipped without a warning.
/// </remarks>
public sealed class FeatureStep : NamedRecipeStepHandler
{
    private readonly IShellFeaturesManager _shellFeaturesManager;
    private readonly IExtensionManager _extensionManager;
    private readonly ILogger _logger;

    public FeatureStep(
        IShellFeaturesManager shellFeaturesManager,
        IExtensionManager extensionManager,
        ILogger<FeatureStep> logger)
        : base("Feature")
    {
        _shellFeaturesManager = shellFeaturesManager;
        _extensionManager = extensionManager;
        _logger = logger;
    }

    protected override async Task HandleAsync(RecipeExecutionContext context)
    {
        var step = context.Step.ToObject<FeatureStepModel>();

        var features = (await _shellFeaturesManager.GetAvailableFeaturesAsync()).ToArray();
        var installedIds = new HashSet<string>(_extensionManager.GetFeatures().Select(feature => feature.Id), StringComparer.Ordinal);
        var recipeName = ResolveRecipeName(context);

        // An id that is not installed is skipped so a recipe shared by applications that do not all include the same modules still succeeds.
        // Availability is a separate filter: a feature limited to the default tenant is installed, and is skipped on other tenants without a warning.
        WarnForUnknownFeatures(step.Enable, installedIds, recipeName, enabling: true);
        WarnForUnknownFeatures(step.Disable, installedIds, recipeName, enabling: false);

        var featuresToDisable = features.Where(x => step.Disable?.Contains(x.Id) == true).ToArray();
        var featuresToEnable = features.Where(x => step.Enable?.Contains(x.Id) == true).ToArray();

        if (featuresToDisable.Length > 0 || featuresToEnable.Length > 0)
        {
            await _shellFeaturesManager.UpdateFeaturesAsync(featuresToDisable, featuresToEnable, true);
        }
    }

    private void WarnForUnknownFeatures(string[] featureIds, HashSet<string> installedIds, string recipeName, bool enabling)
    {
        if (featureIds == null || featureIds.Length == 0 || !_logger.IsEnabled(LogLevel.Warning))
        {
            return;
        }

        foreach (var featureId in featureIds.Distinct(StringComparer.Ordinal))
        {
            if (string.IsNullOrEmpty(featureId) || installedIds.Contains(featureId))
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

    internal sealed class FeatureStepModel
    {
        public string Name { get; set; }
        public string[] Disable { get; set; }
        public string[] Enable { get; set; }
    }
}
