namespace OrchardCore.Deployment.ViewModels;

/// <summary>
/// The model of the <c>DeploymentStep_Thumbnail</c> shape, which renders a type of step that can be added to a deployment
/// plan.
/// </summary>
public class DeploymentStepThumbnailViewModel
{
    /// <summary>
    /// The ID of the deployment plan the step is added to.
    /// </summary>
    public long DeploymentPlanId { get; set; }

    public DeploymentStep DeploymentStep { get; set; }

    /// <summary>
    /// The name of the type of step.
    /// </summary>
    public string Type { get; set; }
}
