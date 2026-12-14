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
    /// <summary>Gets the "Custom File" text.</summary>
    public static readonly LocalizationSource CustomFile = LocalizationSource.Create("Custom File", typeof(DeploymentLocalizationSources));

    /// <summary>Gets the "Deployment" text.</summary>
    public static readonly LocalizationSource Deployment = LocalizationSource.Create("Deployment", typeof(DeploymentLocalizationSources));

    /// <summary>Gets the "Deployment Plans" text.</summary>
    public static readonly LocalizationSource DeploymentPlans = LocalizationSource.Create("Deployment Plans", typeof(DeploymentLocalizationSources));

    /// <summary>Gets the "JSON Recipe" text.</summary>
    public static readonly LocalizationSource JsonRecipe = LocalizationSource.Create("JSON Recipe", typeof(DeploymentLocalizationSources));

    /// <summary>Gets the "Recipe File" text.</summary>
    public static readonly LocalizationSource RecipeFile = LocalizationSource.Create("Recipe File", typeof(DeploymentLocalizationSources));

    /// <summary>The "Deployment plans" card name.</summary>
    public static readonly LocalizationSource DeploymentPlansCard = LocalizationSource.Create("Deployment plans", typeof(DeploymentLocalizationSources),
        note: "Card name.");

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
