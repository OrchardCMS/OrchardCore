using OrchardCore.DisplayManagement;

namespace OrchardCore.Deployment.ViewModels;

public class DisplayDeploymentPlanThumbnailViewModel
{
    public string Category { get; set; }

    public string CategoryId { get; set; }

    public Shape Thumbnail { get; set; }

    public string Type { get; set; }
}
