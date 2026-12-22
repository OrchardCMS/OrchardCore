using OrchardCore.Admin.Models;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Admin;

public static class AdminListShapeExtensions
{
    /// <summary>
    /// Creates the <c>AdminListActions</c> shape rendering the <c>Actions</c> and <c>ActionsMenu</c> zones of a row
    /// in the configured actions layout, e.g. <c>@await DisplayAsync(Shape.CreateAdminListActions())</c> in a row
    /// template.
    /// </summary>
    /// <param name="row">The row shape, e.g. a <c>SummaryAdmin</c> shape.</param>
    /// <param name="listName">The name of the list the row belongs to. When empty, it is read from the row, on which the list sets it.</param>
    public static Shape CreateAdminListActions(this Shape row, string listName = null)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (string.IsNullOrEmpty(listName) && row.Arguments is { } arguments && arguments.TryGetValue(AdminListConstants.ListNameArgument, out var value))
        {
            listName = value as string;
        }

        return new Shape(AdminListConstants.ActionsShapeType, new AdminListActionsViewModel
        {
            Row = row,
            ListName = listName,
        });
    }
}
