using OrchardCore.ContentManagement;

namespace OrchardCore.Menu.ViewModels;

/// <summary>
/// The model of the <c>Menu</c> shape. The menu is found from its alias, or from its content item ID.
/// </summary>
public class MenuViewModel : IContent
{
    /// <summary>
    /// The handle of the menu, for instance <c>alias:main-menu</c>.
    /// </summary>
    public string Alias { get; set; }

    /// <summary>
    /// The ID of the content item of the menu, when no alias is set.
    /// </summary>
    public string ContentItemId { get; set; }

    /// <summary>
    /// The content item of the menu, or <see langword="null"/> when it isn't found.
    /// </summary>
    public ContentItem ContentItem { get; set; }

    /// <summary>
    /// The display text of the menu.
    /// </summary>
    public string MenuName { get; set; }
}
