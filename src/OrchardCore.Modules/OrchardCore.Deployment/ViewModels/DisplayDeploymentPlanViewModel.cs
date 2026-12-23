using OrchardCore.DisplayManagement;

namespace OrchardCore.Deployment.ViewModels;

public class DisplayDeploymentPlanViewModel
{
    public DeploymentPlan DeploymentPlan { get; set; }

    public IEnumerable<DisplayDeploymentPlanCategoryViewModel> Categories { get; set; }

    public IEnumerable<Shape> Items { get; set; }

    public IEnumerable<DisplayDeploymentPlanThumbnailViewModel> Thumbnails { get; set; }
}
