using OrchardCore.RateLimits.Models;

namespace OrchardCore.RateLimits.ViewModels;

/// <summary>
/// The model of the <c>RateLimitLimiter_Buttons_SummaryAdmin</c> shape, the actions of a limiter of a policy.
/// </summary>
public class RateLimitLimiterButtonsViewModel
{
    public RateLimitLimiter Limiter { get; set; }

    /// <summary>
    /// The ID of the policy of the limiter.
    /// </summary>
    public string PolicyId { get; set; }

    public bool AreLimiterChangesAllowed { get; set; } = true;

    /// <summary>
    /// The reason why the limiters can't be changed.
    /// </summary>
    public string PublishedPolicyLimiterMessage { get; set; }
}
