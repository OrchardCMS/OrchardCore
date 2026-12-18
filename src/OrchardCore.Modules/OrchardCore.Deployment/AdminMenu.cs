using Microsoft.Extensions.Localization;
using OrchardCore.Navigation;

namespace OrchardCore.Deployment;

public sealed class AdminMenu : AdminNavigationProvider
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
                .Add(S["Deployments"], S["Deployments"].PrefixPosition(), import => import
                    .Add(S["Plans"], S["Plans"].PrefixPosition("1"), deployment => deployment
                        .Action("Index", "DeploymentPlan", "OrchardCore.Deployment")
                        .Permission(DeploymentPermissions.Export)
                        .LocalNav()
                    )
                    .Add(S["Package import"], S["Package import"].PrefixPosition(), deployment => deployment
                        .Action("Index", "Import", "OrchardCore.Deployment")
                        .Permission(DeploymentPermissions.Import)
                        .LocalNav()
                    )
                    .Add(S["JSON import"], S["JSON import"].PrefixPosition(), deployment => deployment
                        .Action("Json", "Import", "OrchardCore.Deployment")
                        .Permission(DeploymentPermissions.Import)
                        .LocalNav()
                    )
                )
            );

        return ValueTask.CompletedTask;
    }
}
