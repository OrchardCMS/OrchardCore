using Microsoft.AspNetCore.Mvc.Rendering;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Admin.Models;

/// <summary>
/// The model of the <c>AdminList</c> shape, created by the <c>admin-list</c> tag from the
/// <see cref="AdminListContext"/> of the page.
/// </summary>
public class AdminListViewModel : AdminListContext
{
    public AdminListViewModel()
    {
    }

    /// <summary>
    /// Creates the model of a list from what the page provides, which is left unchanged when the list is built.
    /// </summary>
    public AdminListViewModel(AdminListContext context)
        : base(context)
    {
    }

    /// <summary>
    /// The name of the list, e.g. <c>Contents</c>.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// The shapes of the rows, built with the display type of the layout, or <see langword="null"/> until the list is
    /// built.
    /// </summary>
    public IReadOnlyList<Shape> Rows { get; set; }

    /// <summary>
    /// How the cells of each column are rendered, or <see langword="null"/> in the <c>List</c> layout.
    /// </summary>
    public IReadOnlyList<AdminListCellRendering> CellRenderings { get; set; }

    /// <summary>
    /// The selector offering the other layouts of the list.
    /// </summary>
    public Shape LayoutSelector { get; set; }
}

/// <summary>
/// The model of the <c>AdminListCell</c> shape, which renders a cell of a layout with columns.
/// </summary>
public class AdminListCellViewModel
{
    /// <summary>
    /// The name of the list.
    /// </summary>
    public string ListName { get; set; }

    /// <summary>
    /// The shape of the row.
    /// </summary>
    public Shape Row { get; set; }

    /// <summary>
    /// The column of the cell.
    /// </summary>
    public AdminListColumn Column { get; set; }
}

/// <summary>
/// The model of the <c>AdminListActions</c> shape, which renders the actions of a row.
/// </summary>
public class AdminListActionsViewModel
{
    /// <summary>
    /// The name of the list, or <see langword="null"/>.
    /// </summary>
    public string ListName { get; set; }

    /// <summary>
    /// The shape of the row, with its <c>Actions</c> and <c>ActionsMenu</c> zones.
    /// </summary>
    public Shape Row { get; set; }

    /// <summary>
    /// The layout of the actions, or <see langword="null"/> to use the one of the admin settings.
    /// </summary>
    public AdminListActionsLayout? Layout { get; set; }
}

/// <summary>
/// The model of the <c>AdminListToolbar</c> shape, which renders the item count, the select-all checkbox and the bulk
/// actions of a list.
/// </summary>
public class AdminListToolbarViewModel
{
    /// <summary>
    /// The number of items displayed.
    /// </summary>
    public int ItemsCount { get; set; }

    /// <summary>
    /// The total number of items, or <see langword="null"/> to use <see cref="ItemsCount"/>.
    /// </summary>
    public int? TotalItemCount { get; set; }

    /// <summary>
    /// The index of the first displayed item, or <see langword="null"/> when the first page is displayed.
    /// </summary>
    public int? StartIndex { get; set; }

    /// <summary>
    /// The index of the last displayed item, or <see langword="null"/> to compute it from the first one.
    /// </summary>
    public int? EndIndex { get; set; }

    /// <summary>
    /// Whether the select-all checkbox is rendered before the item count.
    /// </summary>
    public bool ShowSelectAll { get; set; } = true;

    /// <summary>
    /// The bulk actions. The <see cref="SelectListItem.Value"/> of each is the name of the action posted with the form.
    /// </summary>
    public IList<SelectListItem> BulkActions { get; set; }

    /// <summary>
    /// A shape rendered at the end of the toolbar, e.g. the filters of the list.
    /// </summary>
    public Shape Actions { get; set; }
}

/// <summary>
/// The model of the <c>AdminListSearch</c> shape, which renders the search bar of a list. The shapes of its
/// <c>Filters</c> zone are rendered before the input.
/// </summary>
public class AdminListSearchViewModel
{
    /// <summary>
    /// The name of the input, e.g. <c>Options.Search</c>.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// The current search text.
    /// </summary>
    public string Value { get; set; }

    /// <summary>
    /// The placeholder of the input, or <see langword="null"/> to use the default one.
    /// </summary>
    public string Placeholder { get; set; }

    /// <summary>
    /// The id of the input. The default one is read by the script of the lists.
    /// </summary>
    public string Id { get; set; } = "search-box";

    /// <summary>
    /// The name of the search button.
    /// </summary>
    public string SubmitName { get; set; } = "submit.Filter";

    /// <summary>
    /// Whether the input takes the focus when the page opens.
    /// </summary>
    public bool Autofocus { get; set; } = true;
}

/// <summary>
/// The model of the <c>AdminListLayoutSelector</c> shape, which offers the layouts of a list.
/// </summary>
public class AdminListLayoutSelectorViewModel
{
    /// <summary>
    /// The name of the list.
    /// </summary>
    public string ListName { get; set; }

    /// <summary>
    /// The layout that is rendered, or <see langword="null"/> to use the one of the list.
    /// </summary>
    public AdminListLayout? Current { get; set; }

    /// <summary>
    /// Whether the site lets the users select a layout.
    /// </summary>
    public bool ShowSelector { get; set; }

    /// <summary>
    /// The URL of the page in the <c>List</c> layout.
    /// </summary>
    public string ListUrl { get; set; }

    /// <summary>
    /// The URL of the page in the <c>Grid</c> layout.
    /// </summary>
    public string GridUrl { get; set; }
}
