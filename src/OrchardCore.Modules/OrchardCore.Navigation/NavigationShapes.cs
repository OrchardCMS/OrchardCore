using Microsoft.Extensions.DependencyInjection;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.Mvc.Utilities;

namespace OrchardCore.Navigation;

public class NavigationShapes : ShapeTableProvider
{
    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("Navigation")
            .OnDisplaying(async context =>
            {
                var menu = context.Shape;
                var menuName = menu.GetModel<NavigationViewModel>().MenuName;

                menu.Classes.Add("menu-" + menuName.HtmlClassify());
                menu.Classes.Add("menu");
                menu.AddAlternates(NavigationAlternatesFactory.GetNavigationAlternates(menuName));

                if (menu.HasItems)
                {
                    return;
                }

                // The menu is populated when it is about to be rendered, so this doesn't run when it is found in the cache.
                var viewContext = context.ServiceProvider.GetRequiredService<ViewContextAccessor>().ViewContext;

                foreach (var navigationManager in context.ServiceProvider.GetServices<INavigationManager>())
                {
                    var menuItems = await navigationManager.BuildMenuAsync(menuName, viewContext);

                    NavigationHelper.PopulateMenu(menu, menuItems, viewContext);
                }
            });

        builder.Describe("NavigationItem")
            .OnDisplaying(context =>
            {
                var item = context.Shape.GetModel<NavigationItemViewModel>();

                context.Shape.AddAlternates(NavigationAlternatesFactory.GetNavigationItemAlternates(item.Menu?.MenuName, item.Level));
            });

        builder.Describe("NavigationItemLink")
            .OnDisplaying(context =>
            {
                var item = context.Shape.GetModel<NavigationItemViewModel>();

                // NavigationItemLink__level__[level] e.g. NavigationItemLink-level-2
                // NavigationItemLink__[MenuName] e.g. NavigationItemLink-Main-Menu
                // NavigationItemLink__[MenuName]__level__[level] e.g. NavigationItemLink-Main-Menu-level-2
                // NavigationItemLink_Id__[Id] e.g. NavigationItemLink-contents.Id
                context.Shape.AddAlternates(NavigationAlternatesFactory.GetNavigationItemLinkAlternates(item.Menu?.MenuName, item.Level, context.Shape.Id));
            });

        builder.Describe("NavigationItemText")
            .OnDisplaying(context =>
            {
                // NavigationItemText_Id__[Id] e.g. NavigationItemText-contents.Id
                if (!string.IsNullOrEmpty(context.Shape.Id))
                {
                    context.Shape.AddAlternates(NavigationAlternatesFactory.GetNavigationItemTextAlternates(context.Shape.Id));
                }
            });

        return ValueTask.CompletedTask;
    }
}
