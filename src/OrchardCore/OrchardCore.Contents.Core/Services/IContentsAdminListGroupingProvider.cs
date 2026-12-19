using OrchardCore.Admin;
using OrchardCore.ContentManagement;
using YesSql;

namespace OrchardCore.Contents.Services;

/// <summary>
/// A grouping option of the content items admin list. Besides grouping the items of a page, it orders the filtered
/// query by its group key, so that the rows of a group are contiguous across pages.
/// </summary>
public interface IContentsAdminListGroupingProvider : IAdminListGroupingProvider
{
    /// <summary>
    /// Orders the filtered query by the group key, with <c>OrderBy</c> or <c>OrderByDescending</c>, which replace
    /// any previous order. The selected sort of the list is then added after it, ordering the items of each group.
    /// The query must keep every item, e.g. it can only join an index that has a record for every content item.
    /// </summary>
    /// <param name="query">The filtered query.</param>
    /// <returns>The ordered query.</returns>
    IQuery<ContentItem> OrderByGroup(IQuery<ContentItem> query);
}