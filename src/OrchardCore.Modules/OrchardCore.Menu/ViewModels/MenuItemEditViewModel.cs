using OrchardCore.ContentManagement;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Menu.ViewModels;

/// <summary>
/// The model of the pages that create and edit a menu item.
/// </summary>
public class MenuItemEditViewModel
{
    public ContentItem ContentItem { get; set; }

    public Shape Editor { get; set; }

    /// <summary>
    /// The ID of the content item of the menu.
    /// </summary>
    public string MenuContentItemId { get; set; }

    /// <summary>
    /// The ID of the edited item, or of the parent of a created one.
    /// </summary>
    public string MenuItemId { get; set; }

    public string MenuDisplayText { get; set; }

    public bool IsMenuDraft { get; set; }
}
