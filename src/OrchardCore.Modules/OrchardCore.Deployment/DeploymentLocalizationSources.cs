using OrchardCore.Localization;

namespace OrchardCore.Deployment;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Deployment.DeploymentLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class DeploymentLocalizationSources
{
    /// <summary>Gets the "Custom file" text.</summary>
    public static readonly LocalizationSource CustomFile = LocalizationSource.Create("Custom file", typeof(DeploymentLocalizationSources));

    /// <summary>Gets the "Deployment" text.</summary>
    public static readonly LocalizationSource Deployment = LocalizationSource.Create("Deployment", typeof(DeploymentLocalizationSources));

    /// <summary>Gets the "Deployment plans" text.</summary>
    public static readonly LocalizationSource DeploymentPlans = LocalizationSource.Create("Deployment plans", typeof(DeploymentLocalizationSources));

    /// <summary>Gets the "JSON recipe" text.</summary>
    public static readonly LocalizationSource JsonRecipe = LocalizationSource.Create("JSON recipe", typeof(DeploymentLocalizationSources));

    /// <summary>Gets the "Recipe file" text.</summary>
    public static readonly LocalizationSource RecipeFile = LocalizationSource.Create("Recipe file", typeof(DeploymentLocalizationSources));

    /// <summary>Gets the title of the job that imports a deployment package.</summary>
    public static readonly LocalizationSource ImportJobTitle = LocalizationSource.Create("Deployment package import", typeof(DeploymentLocalizationSources));

    /// <summary>Gets the description of the job that imports a deployment package.</summary>
    public static readonly LocalizationSource ImportJobDescription = LocalizationSource.Create("Imports a deployment package uploaded from the admin.", typeof(DeploymentLocalizationSources));

    /// <summary>The "Recipe" card name.</summary>
    public static readonly LocalizationSource Recipe = LocalizationSource.Create("Recipe", typeof(DeploymentLocalizationSources),
        note: "Card name.");

    /// <summary>The "Package" card name.</summary>
    public static readonly LocalizationSource Package = LocalizationSource.Create("Package", typeof(DeploymentLocalizationSources),
        note: "Card name.");

    /// <summary>The "File" card name.</summary>
    public static readonly LocalizationSource File = LocalizationSource.Create("File", typeof(DeploymentLocalizationSources),
        note: "Card name.");

    /// <summary>The "Metadata" card name.</summary>
    public static readonly LocalizationSource Metadata = LocalizationSource.Create("Metadata", typeof(DeploymentLocalizationSources),
        note: "Card name.");
}
