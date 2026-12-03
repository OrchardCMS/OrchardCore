using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Contents.ViewModels;
using YesSql;

namespace OrchardCore.Contents.Services;

internal static class ContentsOrderExtensions
{
    /// <summary>
    /// Orders the query by the sort of the content items admin list, replacing any previous order.
    /// </summary>
    public static IQuery<ContentItem> OrderByContentsOrder(this IQuery<ContentItem> query, ContentsOrder order)
    {
        var index = query.With<ContentItemIndex>();

        return order switch
        {
            ContentsOrder.Published => index.OrderByDescending(cr => cr.PublishedUtc).ThenBy(cr => cr.Id),
            ContentsOrder.Created => index.OrderByDescending(cr => cr.CreatedUtc).ThenBy(cr => cr.Id),
            ContentsOrder.Title => index.OrderBy(cr => cr.DisplayText).ThenBy(cr => cr.Id),

            // Both columns go in the same direction, in the order of the indexes on ModifiedUtc, so that these can be read backward.
            // MySQL and SQL Server can't read an index in two directions, they would sort every match instead.
            _ => index.OrderByDescending(cr => cr.ModifiedUtc).ThenByDescending(cr => cr.DocumentId),
        };
    }

    /// <summary>
    /// Adds the sort of the content items admin list after the current order of the query.
    /// </summary>
    public static IQuery<ContentItem> ThenByContentsOrder(this IQuery<ContentItem> query, ContentsOrder order)
    {
        var index = query.With<ContentItemIndex>();

        return order switch
        {
            ContentsOrder.Published => index.ThenByDescending(cr => cr.PublishedUtc).ThenBy(cr => cr.Id),
            ContentsOrder.Created => index.ThenByDescending(cr => cr.CreatedUtc).ThenBy(cr => cr.Id),
            ContentsOrder.Title => index.ThenBy(cr => cr.DisplayText).ThenBy(cr => cr.Id),
            _ => index.ThenByDescending(cr => cr.ModifiedUtc).ThenByDescending(cr => cr.DocumentId),
        };
    }
}
