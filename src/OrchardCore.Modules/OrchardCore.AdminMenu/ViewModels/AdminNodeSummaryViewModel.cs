using OrchardCore.Navigation;

namespace OrchardCore.AdminMenu.ViewModels;

/// <summary>
/// The model of the <c>MenuItem_TreeSummary</c> shape, which renders a node in the editor of an admin menu.
/// </summary>
public class AdminNodeSummaryViewModel
{
    /// <summary>
    /// The ID of the admin menu.
    /// </summary>
    public string AdminMenuId { get; set; }

    /// <summary>
    /// The node.
    /// </summary>
    public MenuItem MenuItem { get; set; }

    /// <summary>
    /// The position of the node among its siblings, prefixed with the ones of its parents, e.g. <c>0-2</c>.
    /// </summary>
    public string Index { get; set; }
}
