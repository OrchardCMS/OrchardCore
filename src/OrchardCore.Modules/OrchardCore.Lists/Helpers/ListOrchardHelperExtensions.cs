using System.Linq.Expressions;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Lists.Helpers;
using YesSql;

#pragma warning disable CA1050 // Declare types in namespaces
public static class ListOrchardHelperExtensions
#pragma warning restore CA1050 // Declare types in namespaces
{
    /// <summary>
    /// Returns list count.
    /// </summary>
    /// <param name="orchardHelper">The <see cref="IOrchardHelper"/>.</param>
    /// <param name="listContentItemId">The list content item id.</param>
    /// <param name="itemPredicate">The optional predicate applied to each item. By default published items only.</param>
    /// <param name="listPartName">The optional name of the list part owning the items. By default the items of all the list parts.</param>
    /// <returns>A number of list items satisfying given predicate.</returns>
    public static Task<int> QueryListItemsCountAsync(this IOrchardHelper orchardHelper, string listContentItemId, Expression<Func<ContentItemIndex, bool>> itemPredicate = null, string listPartName = null)
    {
        var session = orchardHelper.HttpContext.RequestServices.GetService<ISession>();

        return ListQueryHelpers.QueryListItemsCountAsync(session, listContentItemId, itemPredicate, listPartName);
    }

    /// <summary>
    /// Returns list items.
    /// </summary>
    /// <param name="orchardHelper">The <see cref="IOrchardHelper"/>.</param>
    /// <param name="listContentItemId">The list content item id.</param>
    /// <param name="itemPredicate">The optional predicate applied to each item. By default published items only.</param>
    /// <param name="listPartName">The optional name of the list part owning the items. By default the items of all the list parts.</param>
    /// <returns>An enumerable of list items satisfying given predicate.</returns>
    public static Task<IEnumerable<ContentItem>> QueryListItemsAsync(this IOrchardHelper orchardHelper, string listContentItemId, Expression<Func<ContentItemIndex, bool>> itemPredicate = null, string listPartName = null)
    {
        var session = orchardHelper.HttpContext.RequestServices.GetService<ISession>();

        return ListQueryHelpers.QueryListItemsAsync(session, listContentItemId, itemPredicate, listPartName);
    }
}
