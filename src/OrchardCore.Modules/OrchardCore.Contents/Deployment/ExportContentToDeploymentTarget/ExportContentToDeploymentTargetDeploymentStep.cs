using OrchardCore.Deployment;
using OrchardCore.Localization;

namespace OrchardCore.Contents.Deployment.ExportContentToDeploymentTarget;

/// <summary>
/// Adds content selected with export content to deployment plan target feature to a <see cref="DeploymentPlanResult"/>.
/// </summary>
public class ExportContentToDeploymentTargetDeploymentStep : DeploymentStep, IDeploymentStepDescriptor
{
    /// <summary>Gets or sets explicit tenant content IDs; null retains the existing admin form selection.</summary>
    public string[] ContentItemIds { get; set; }

    /// <summary>Gets or sets whether explicit selections export latest instead of published versions.</summary>
    public bool Latest { get; set; }

    public static string Name => nameof(ExportContentToDeploymentTargetDeploymentStep);

    public static LocalizationSource Category => CommonLocalizationSources.ContentManagement;

    public static LocalizationSource Title => ContentsLocalizationSources.ExportContentToDeploymentTarget;
}
