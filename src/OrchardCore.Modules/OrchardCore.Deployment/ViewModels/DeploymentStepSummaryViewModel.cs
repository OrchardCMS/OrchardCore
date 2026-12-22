namespace OrchardCore.Deployment.ViewModels;

/// <summary>
/// The model of the <c>DeploymentStep_Summary</c> shape, which renders a step of a deployment plan.
/// </summary>
public class DeploymentStepSummaryViewModel
{
    public long DeploymentPlanId { get; set; }

    public DeploymentStep DeploymentStep { get; set; }
}
