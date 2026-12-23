using OrchardCore.DisplayManagement;

namespace OrchardCore.Admin;

/// <summary>
/// Well-known admin list shape and argument names.
/// </summary>
public static class AdminListConstants
{
    /// <summary>
    /// The shape type rendering an admin list.
    /// </summary>
    public const string ShapeType = "AdminList";

    /// <summary>
    /// The shape type rendering a single cell of an admin list with columns.
    /// </summary>
    public const string CellShapeType = "AdminListCell";

    /// <summary>
    /// The shape type rendering the actions of an admin list row.
    /// </summary>
    public const string ActionsShapeType = "AdminListActions";

    /// <summary>
    /// The shape type rendering the toolbar of an admin list, above its rows.
    /// </summary>
    public const string ToolbarShapeType = "AdminListToolbar";

    /// <summary>
    /// The shape type rendering the search bar of an admin list.
    /// </summary>
    public const string SearchShapeType = "AdminListSearch";

    /// <summary>
    /// The shape type rendering the layouts a user can switch a list to.
    /// </summary>
    public const string LayoutSelectorShapeType = "AdminListLayoutSelector";

    /// <summary>
    /// The name of the argument that contains the name of the list a row belongs to, see <see cref="Shape.Arguments"/>.
    /// </summary>
    public const string ListNameArgument = "ListName";
}
