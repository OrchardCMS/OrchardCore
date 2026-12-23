namespace OrchardCore.AdminMenu.ViewModels;

/// <summary>
/// The model of the <c>MenuItem_TreeThumbnail</c> shape, which renders a type of node that can be added to an admin menu.
/// </summary>
public class AdminNodeThumbnailViewModel
{
    /// <summary>
    /// The name of the type of node.
    /// </summary>
    public string Type { get; set; }

    /// <summary>
    /// The ID of the admin menu the node is added to.
    /// </summary>
    public string AdminMenuId { get; set; }
}
