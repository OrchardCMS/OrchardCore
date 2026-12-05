using Microsoft.Extensions.Localization;
using OrchardCore.Integrations.Controllers;
using OrchardCore.Mvc.Core.Utilities;
using OrchardCore.Navigation;

namespace OrchardCore.Integrations;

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
                .Add(S["Integrations"], S["Integrations"].PrefixPosition(), integrations => integrations
                    .AddClass("integrations")
                    .Id("integrations")
                    .Action(nameof(AdminController.Index), typeof(AdminController).ControllerName(), IntegrationConstants.FeatureId)
                    .Permission(IntegrationPermissions.ManageIntegrations)
                    .LocalNav()
                )
            );

        return ValueTask.CompletedTask;
    }
}
