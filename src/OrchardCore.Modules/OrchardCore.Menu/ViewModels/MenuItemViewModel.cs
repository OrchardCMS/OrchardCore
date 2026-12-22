using OrchardCore.ContentManagement;

namespace OrchardCore.Menu.ViewModels;

/// <summary>
/// The model of the <c>MenuItem</c> and <c>MenuItemLink</c> shapes. The items of the shape are the sub items.
/// </summary>
public class MenuItemViewModel : IContent
{
    /// <summary>
    /// The content item of the menu item.
    /// </summary>
    public ContentItem ContentItem { get; set; }

    /// <summary>
    /// The level of the item in the menu, from zero.
    /// </summary>
    public int Level { get; set; }

    /// <summary>
    /// The menu the item belongs to.
    /// </summary>
    public MenuViewModel Menu { get; set; }
}
