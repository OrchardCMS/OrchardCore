using Microsoft.AspNetCore.Mvc.Rendering;

namespace OrchardCore.RateLimits.ViewModels;

/// <summary>
/// The model of the <c>RateLimitsToolbar</c> shape, the toolbar of the list of rate limit policies.
/// </summary>
public class RateLimitsToolbarViewModel
{
    /// <summary>
    /// The number of policies displayed.
    /// </summary>
    public int ItemsCount { get; set; }

    public IEnumerable<SelectListItem> BulkActions { get; set; } = [];
}
