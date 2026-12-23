using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display.ViewModels;
using OrchardCore.Menu.Models;

namespace OrchardCore.Menu.ViewModels;

/// <summary>
/// The model of the <c>MenuItem_Admin</c> shape, which renders a menu item in the editor of a menu.
/// </summary>
public class MenuItemAdminViewModel : ContentItemViewModel
{
    public MenuItemAdminViewModel(ContentItem contentItem)
        : base(contentItem)
    {
    }

    /// <summary>
    /// The menu being edited.
    /// </summary>
    public MenuPart MenuPart { get; set; }

    /// <summary>
    /// The position of the item among its siblings, prefixed with the ones of its parents, e.g. <c>0-2</c>.
    /// </summary>
    public string Index { get; set; }

    /// <summary>
    /// The number of parents of the item.
    /// </summary>
    public int Depth { get; set; }
}
