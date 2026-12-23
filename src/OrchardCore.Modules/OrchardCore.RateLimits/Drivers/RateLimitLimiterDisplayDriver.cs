using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.RateLimits.Models;
using OrchardCore.RateLimits.ViewModels;

namespace OrchardCore.RateLimits.Drivers;

public sealed class RateLimitLimiterDisplayDriver : DisplayDriver<RateLimitLimiter>
{
    public override Task<IDisplayResult> DisplayAsync(RateLimitLimiter limiter, BuildDisplayContext context)
    {
        return CombineAsync(
            View("RateLimitLimiter_Buttons_SummaryAdmin", new RateLimitLimiterButtonsViewModel { Limiter = limiter }).Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Actions:1")
        );
    }
}
