using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Deployment.ViewModels;

public class EditDeploymentPlanStepViewModel
{
    public long DeploymentPlanId { get; set; }
    public string DeploymentStepId { get; set; }
    public string DeploymentStepType { get; set; }
    public Shape Editor { get; set; }

    [BindNever]
    public DeploymentStep DeploymentStep { get; set; }
}
