using OrchardCore.DisplayManagement;

namespace OrchardCore.RateLimits.ViewModels;

public class RateLimiterEditorViewModel
{
    public string DisplayName { get; set; }

    public string Description { get; set; }

    public string DocumentationUrl { get; set; }

    public Shape Editor { get; set; }
}
