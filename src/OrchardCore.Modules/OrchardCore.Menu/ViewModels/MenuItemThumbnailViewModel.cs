using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display.ViewModels;

namespace OrchardCore.Menu.ViewModels;

/// <summary>
/// The model of the <c>MenuItem_Thumbnail</c> shape, which renders a type of menu item that can be added to a menu.
/// </summary>
public class MenuItemThumbnailViewModel : ContentItemViewModel
{
    public MenuItemThumbnailViewModel(ContentItem contentItem)
        : base(contentItem)
    {
    }

    /// <summary>
    /// The content type of the menu item.
    /// </summary>
    public string MenuItemType { get; set; }

    /// <summary>
    /// The name of the content type.
    /// </summary>
    public string MenuItemTypeDisplayName { get; set; }

    /// <summary>
    /// The ID of the menu the item is added to.
    /// </summary>
    public string MenuContentItemId { get; set; }
}
