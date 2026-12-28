using OrchardCore.AdminMenu.AdminNodes;
using OrchardCore.AdminMenu.Models;
using OrchardCore.DataLocalization.Models;
using OrchardCore.DataLocalization.Services;
using OrchardCore.Documents;
using OrchardCore.Environment.Shell;
using OrchardCore.Localization;
using OrchardCore.Localization.Data;
using OrchardCore.Navigation;
using OrchardCore.Tests.Apis.Context;
using AdminMenuModel = OrchardCore.AdminMenu.Models.AdminMenu;

namespace OrchardCore.AdminMenu.Services.Tests;

public sealed class AdminMenuServiceTests
{
    [Fact]
    public async Task SaveAsync_RenamedMenu_UpdatesItsItemsAndMovesTheirTranslations()
    {
        // Arrange
        var list = new AdminMenuList { AdminMenu = { CreateMenu("1", "Old"), CreateMenu("2", "Other") } };
        var (service, store) = CreateService(list);

        // Act
        // The editor of an admin menu changes the name of the loaded menu.
        list.AdminMenu[0].Name = "New";
        await service.SaveAsync(list.AdminMenu[0]);

        // Assert
        AssertMenuName("New", list.AdminMenu[0]);
        AssertMenuName("Other", list.AdminMenu[1]);
        store.Verify(s => s.MoveContextAsync("Admin Menus:Old", "Admin Menus:New", false), Times.Once);
        store.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SaveAsync_MenuReplacedWithAnotherName_MovesTheTranslations()
    {
        // Arrange
        var list = new AdminMenuList { AdminMenu = { CreateMenu("1", "Old") } };
        var (service, store) = CreateService(list);

        // Act
        // A recipe replaces the menu that has the same id, with items that have the new name.
        await service.SaveAsync(CreateMenu("1", "New"));

        // Assert
        AssertMenuName("New", Assert.Single(list.AdminMenu));
        store.Verify(s => s.MoveContextAsync("Admin Menus:Old", "Admin Menus:New", false), Times.Once);
        store.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SaveAsync_AnotherMenuHasThePreviousName_KeepsItsTranslations()
    {
        // Arrange
        var list = new AdminMenuList { AdminMenu = { CreateMenu("1", "Same"), CreateMenu("2", "Same") } };
        var (service, store) = CreateService(list);

        // Act
        list.AdminMenu[0].Name = "New";
        await service.SaveAsync(list.AdminMenu[0]);

        // Assert
        AssertMenuName("Same", list.AdminMenu[1]);
        store.Verify(s => s.MoveContextAsync("Admin Menus:Same", "Admin Menus:New", true), Times.Once);
        store.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("1")]
    [InlineData("2")]
    public async Task SaveAsync_NewOrUnchangedName_MovesNothing(string id)
    {
        // Arrange
        var list = new AdminMenuList { AdminMenu = { CreateMenu("1", "Menu") } };
        var (service, store) = CreateService(list);

        // Act
        await service.SaveAsync(CreateMenu(id, "Menu"));

        // Assert
        store.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SaveAsync_RenamedMenuOfASite_KeepsTheTranslationsOfItsItems(bool dataLocalizationEnabled)
    {
        using var context = new SiteContext { RecipeName = "Blog" };
        await context.InitializeAsync();

        if (dataLocalizationEnabled)
        {
            await context.UsingTenantScopeAsync(async scope =>
            {
                var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
                var features = (await featuresManager.GetAvailableFeaturesAsync()).Where(feature => feature.Id == "OrchardCore.DataLocalization").ToArray();
                await featuresManager.EnableFeaturesAsync(features, force: true);
            });

            await context.WaitForDeferredTasksAsync(TestContext.Current.CancellationToken);

            await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<TranslationsManager>()
                .UpdateTranslationAsync("fr", [new Translation { Context = "Admin Menus:Admin menus", Key = "Main Menu", Value = "Menu principal" }]));
        }

        await context.UsingTenantScopeAsync(async scope =>
        {
            var service = scope.ServiceProvider.GetRequiredService<IAdminMenuService>();
            var menu = Assert.Single((await service.LoadAdminMenuListAsync()).AdminMenu);
            menu.Name = "Shortcuts";
            await service.SaveAsync(menu);
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            AssertMenuName("Shortcuts", Assert.Single(await scope.ServiceProvider.GetRequiredService<IAdminMenuAccessor>().GetAdminMenusAsync()));

            if (dataLocalizationEnabled)
            {
                using var _ = CultureScope.Create("fr");
                Assert.Equal("Menu principal", scope.ServiceProvider.GetRequiredService<IDataLocalizer>()["Main Menu", DataLocalizationContext.AdminMenu("Shortcuts")].Value);
            }
        });
    }

    private static void AssertMenuName(string name, AdminMenuModel menu)
    {
        Assert.Equal(name, menu.Name);
        Assert.All(GetItems(menu.MenuItems), item => Assert.Equal(name, item.MenuName));

        static IEnumerable<MenuItem> GetItems(IEnumerable<MenuItem> items)
            => items.SelectMany(item => GetItems(item.Items).Prepend(item));
    }

    private static AdminMenuModel CreateMenu(string id, string name)
        => new()
        {
            Id = id,
            Name = name,
            MenuItems =
            [
                new PlaceholderAdminNode
                {
                    MenuName = name,
                    LinkText = "Content",
                    Items = [new LinkAdminNode { MenuName = name, LinkText = "Drafts" }],
                },
            ],
        };

    private static (AdminMenuService Service, Mock<IDataTranslationStore> Store) CreateService(AdminMenuList list)
    {
        var documentManager = new Mock<IDocumentManager<AdminMenuList>>();
        documentManager.Setup(m => m.GetOrCreateMutableAsync(It.IsAny<Func<Task<AdminMenuList>>>())).ReturnsAsync(list);

        var store = new Mock<IDataTranslationStore>();

        return (new AdminMenuService(documentManager.Object, [store.Object]), store);
    }
}
