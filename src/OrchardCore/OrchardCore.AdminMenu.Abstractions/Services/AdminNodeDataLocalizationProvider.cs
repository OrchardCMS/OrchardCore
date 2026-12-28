using OrchardCore.AdminMenu.Models;
using OrchardCore.Localization.Data;
using OrchardCore.Navigation;

namespace OrchardCore.AdminMenu.Services;

public abstract class AdminNodeDataLocalizationProvider : ILocalizationDataProvider
{
    private readonly IAdminMenuAccessor _adminMenuRetrieval;

    public AdminNodeDataLocalizationProvider(IAdminMenuAccessor adminMenuRetrieval)
    {
        _adminMenuRetrieval = adminMenuRetrieval;
    }

    public abstract Task<IEnumerable<DataLocalizedString>> GetDescriptorsAsync();

    protected async Task<IEnumerable<Models.AdminMenu>> GetAdminMenusAsync()
        => await _adminMenuRetrieval.GetAdminMenusAsync();

    /// <summary>
    /// Gets the nodes of a given type at any level of an admin menu, since the text of a nested node is translated
    /// with the same context as the text of a top-level node.
    /// </summary>
    /// <typeparam name="TNode">The type of the nodes to get.</typeparam>
    /// <param name="adminMenu">The admin menu to get the nodes of.</param>
    /// <returns>The nodes of the given type, each one before its descendants.</returns>
    protected static IEnumerable<TNode> GetNodes<TNode>(Models.AdminMenu adminMenu)
        where TNode : AdminNode
    {
        ArgumentNullException.ThrowIfNull(adminMenu);

        return GetNodes<TNode>(adminMenu.MenuItems);
    }

    private static IEnumerable<TNode> GetNodes<TNode>(IEnumerable<MenuItem> menuItems)
        where TNode : AdminNode
    {
        foreach (var menuItem in menuItems)
        {
            if (menuItem is TNode node)
            {
                yield return node;
            }

            foreach (var descendant in GetNodes<TNode>(menuItem.Items))
            {
                yield return descendant;
            }
        }
    }
}
