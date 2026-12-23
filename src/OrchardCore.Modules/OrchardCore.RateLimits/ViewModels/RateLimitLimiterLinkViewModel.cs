namespace OrchardCore.RateLimits.ViewModels;

/// <summary>
/// The model of the <c>RateLimitLimiter_Link</c> shape, which renders a type of limiter that can be added to a policy.
/// </summary>
public class RateLimitLimiterLinkViewModel
{
    public RateLimiterSourceViewModel Source { get; set; }

    /// <summary>
    /// The ID of the policy the limiter is added to.
    /// </summary>
    public string PolicyId { get; set; }

    public bool AreLimiterChangesAllowed { get; set; } = true;

    /// <summary>
    /// The reason why the limiters can't be changed.
    /// </summary>
    public string PublishedPolicyLimiterMessage { get; set; }
}
