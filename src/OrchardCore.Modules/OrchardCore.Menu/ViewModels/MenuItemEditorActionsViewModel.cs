namespace OrchardCore.Menu.ViewModels;

/// <summary>
/// The model of the <c>MenuItemEditorActions</c> shape, which replaces the actions of a content item in the editor of a
/// menu item.
/// </summary>
public class MenuItemEditorActionsViewModel
{
    /// <summary>
    /// The ID of the content item of the menu the item belongs to.
    /// </summary>
    public string MenuContentItemId { get; set; }
}
