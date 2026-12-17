using Microsoft.Extensions.Localization;
using OrchardCore.Navigation;

namespace OrchardCore.Demo;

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
            .Add(S["Demo"], "10", demo => demo
                .AddClass("demo").Id("demo")
                .Add(S["This menu item 1"], "0", item => item
                    .Add(S["This is menu item 1.1"], subItem => subItem
                        .Action("Index", "Admin", "OrchardCore.Demo"))
                    .Add(S["This is menu item 1.2"], subItem => subItem
                        .Action("Index", "Admin", "OrchardCore.Demo"))
                    .Add(S["This is menu item 1.2"], subItem => subItem
                        .Action("Index", "Admin", "OrchardCore.Demo"))
                )
                .Add(S["This menu item 2"], "0", item => item
                    .Add(S["This is menu item 2.1"], subItem => subItem
                        .Action("Index", "Admin", "OrchardCore.Demo"))
                    .Add(S["This is menu item 2.2"], subItem => subItem
                        .Action("Index", "Admin", "OrchardCore.Demo"))
                    .Add(S["This is menu item 3.2"], subItem => subItem
                        .Action("Index", "Admin", "OrchardCore.Demo"))
                )
                .Add(S["This menu item 3"], "0", item => item
                    .Add(S["This is menu item 3.1"], subItem => subItem
                        .Action("Index", "Admin", "OrchardCore.Demo"))
                    .Add(S["This is menu item 3.2"], subItem => subItem
                        .Action("Index", "Admin", "OrchardCore.Demo"))

                )
                .Add(S["Todo (Liquid - frontend)"], "0", item => item
                    .Action("Index", "Todo", "OrchardCore.Demo")
                )
            );

        return ValueTask.CompletedTask;
    }
}
