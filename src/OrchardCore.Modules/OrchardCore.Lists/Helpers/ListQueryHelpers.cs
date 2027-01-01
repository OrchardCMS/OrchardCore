using System.Linq.Expressions;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Lists.Indexes;
using OrchardCore.Lists.Models;
using YesSql;

namespace OrchardCore.Lists.Helpers;

internal static class ListQueryHelpers
{
    internal static Task<int> QueryListItemsCountAsync(ISession session, string listContentItemId, Expression<Func<ContentItemIndex, bool>> itemPredicate = null, string listPartName = null)
    {
        return session.Query<ContentItem>()
                .With<ContainedPartIndex>(x => x.ListContentItemId == listContentItemId)
                .WithListPart(listPartName)
                .With<ContentItemIndex>(itemPredicate ?? (x => x.Published))
                .CountAsync();
    }

    internal static async Task<IEnumerable<ContentItem>> QueryListItemsAsync(ISession session, string listContentItemId, Expression<Func<ContentItemIndex, bool>> itemPredicate = null, string listPartName = null)
    {
        return await session.Query<ContentItem>()
                .With<ContainedPartIndex>(x => x.ListContentItemId == listContentItemId)
                .WithListPart(listPartName)
                .OrderBy(o => o.Order)
                .ThenBy(o => o.Id)
                .With<ContentItemIndex>(itemPredicate ?? (x => x.Published))
                .ListAsync();
    }

    /// <summary>
    /// Filters the items of the list part with the given name, or doesn't filter them when there is no name. The items
    /// that don't specify a list part belong to the one named 'ListPart'.
    /// </summary>
    internal static IQuery<ContentItem, ContainedPartIndex> WithListPart(this IQuery<ContentItem> query, string listPartName)
    {
        if (string.IsNullOrEmpty(listPartName))
        {
            return query.With<ContainedPartIndex>();
        }

        if (listPartName == nameof(ListPart))
        {
            return query.With<ContainedPartIndex>(x => x.ListPartName == listPartName || x.ListPartName == null || x.ListPartName == "");
        }

        return query.With<ContainedPartIndex>(x => x.ListPartName == listPartName);
    }
}
