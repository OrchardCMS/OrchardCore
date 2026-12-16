using Microsoft.Extensions.Localization;
using OrchardCore.Navigation;
using OrchardCore.RateLimits.Core;
namespace OrchardCore.RateLimits;

internal sealed class AdminMenu : AdminNavigationProvider
{
    internal readonly IStringLocalizer S;

    public AdminMenu(IStringLocalizer<AdminMenu> stringLocalizer)
    {
        S = stringLocalizer;
    }

    protected override ValueTask BuildAsync(NavigationBuilder builder)
    {
        builder
            .Add(S["Tools"], tools => tools
                .Add(S["Rate limits"], S["Rate limits"].PrefixPosition(), rateLimits => rateLimits
                    .Action("Index", "Admin", "OrchardCore.RateLimits")
                    .Permission(RateLimitsPermissions.ManageRateLimits)
                    .LocalNav()
                )
            );

        return ValueTask.CompletedTask;
    }
}
