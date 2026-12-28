using OrchardCore.Localization;

namespace OrchardCore.Deployment.Steps;

/// <summary>
/// Adds a Recipe file to a <see cref="DeploymentPlanResult"/>.
/// </summary>
public class RecipeFileDeploymentStep : DeploymentStep, IDeploymentStepDescriptor
{
    public static string Name => nameof(RecipeFileDeploymentStep);

    public static LocalizationSource Category => DeploymentLocalizationSources.Deployment;

    public static LocalizationSource Title => DeploymentLocalizationSources.RecipeFile;

    public string RecipeName { get; set; }

    public string DisplayName { get; set; }

    public string Description { get; set; }

    public string Author { get; set; }

    public string WebSite { get; set; }

    public string Version { get; set; }

    public bool IsSetupRecipe { get; set; }

    public string Categories { get; set; }

    public string Tags { get; set; }
}
