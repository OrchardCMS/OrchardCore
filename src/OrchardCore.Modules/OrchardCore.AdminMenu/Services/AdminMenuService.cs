using OrchardCore.AdminMenu.Models;
using OrchardCore.Documents;
using OrchardCore.Localization.Data;
using OrchardCore.Navigation;

namespace OrchardCore.AdminMenu.Services;

public class AdminMenuService : IAdminMenuService
{
    private readonly IDocumentManager<AdminMenuList> _documentManager;
    private readonly IEnumerable<IDataTranslationStore> _dataTranslationStores;

    public AdminMenuService(
        IDocumentManager<AdminMenuList> documentManager,
        IEnumerable<IDataTranslationStore> dataTranslationStores)
    {
        _documentManager = documentManager;
        _dataTranslationStores = dataTranslationStores;
    }

    /// <summary>
    /// Loads the admin menus from the store for updating and that should not be cached.
    /// </summary>
    public Task<AdminMenuList> LoadAdminMenuListAsync() => _documentManager.GetOrCreateMutableAsync();

    /// <summary>
    /// Gets the admin menus from the cache for sharing and that should not be updated.
    /// </summary>
    public Task<AdminMenuList> GetAdminMenuListAsync() => _documentManager.GetOrCreateImmutableAsync();

    public async Task SaveAsync(Models.AdminMenu tree)
    {
        var adminMenuList = await LoadAdminMenuListAsync();

        var preexisting = adminMenuList.AdminMenu.FirstOrDefault(x => string.Equals(x.Id, tree.Id, StringComparison.OrdinalIgnoreCase));

        // The name of the menu is part of the context that the texts of its items are translated with. When the menu to
        // save is the loaded one, its previous name is only known from its items.
        var previousNames = new HashSet<string>(StringComparer.Ordinal) { preexisting?.Name };
        UpdateMenuName(tree.MenuItems, tree.Name, previousNames);
        previousNames.RemoveWhere(name => string.IsNullOrEmpty(name) || name == tree.Name);

        // it's new? add it
        if (preexisting == null)
        {
            adminMenuList.AdminMenu.Add(tree);
        }
        else // not new: replace it
        {
            var index = adminMenuList.AdminMenu.IndexOf(preexisting);
            adminMenuList.AdminMenu[index] = tree;
        }

        await _documentManager.UpdateAsync(adminMenuList);

        if (!string.IsNullOrEmpty(tree.Name))
        {
            foreach (var previousName in previousNames)
            {
                // The names of the menus are not unique.
                var isUsed = adminMenuList.AdminMenu.Any(menu => menu != tree && string.Equals(menu.Name, previousName, StringComparison.OrdinalIgnoreCase));

                foreach (var store in _dataTranslationStores)
                {
                    await store.MoveContextAsync(
                        DataLocalizationContext.AdminMenu(previousName),
                        DataLocalizationContext.AdminMenu(tree.Name),
                        keepOriginals: isUsed);
                }
            }
        }
    }

    public Models.AdminMenu GetAdminMenuById(AdminMenuList adminMenuList, string id)
    {
        return adminMenuList.AdminMenu.FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<int> DeleteAsync(Models.AdminMenu tree)
    {
        var adminMenuList = await LoadAdminMenuListAsync();

        var count = adminMenuList.AdminMenu.RemoveAll(x => string.Equals(x.Id, tree.Id, StringComparison.OrdinalIgnoreCase));

        await _documentManager.UpdateAsync(adminMenuList);

        return count;
    }

    private static void UpdateMenuName(IEnumerable<MenuItem> menuItems, string menuName, HashSet<string> previousNames)
    {
        foreach (var menuItem in menuItems)
        {
            previousNames.Add(menuItem.MenuName);
            menuItem.MenuName = menuName;

            UpdateMenuName(menuItem.Items, menuName, previousNames);
        }
    }
}
