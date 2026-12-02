using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Records;
using YesSql;
using YesSql.Services;

namespace OrchardCore.ContentLocalization.Indexes;

/// <summary>
/// Adds the missing <see cref="LocalizationSetIndex"/> records of content items saved while the index didn't exist or
/// the feature was disabled, so that every content item version has one.
/// </summary>
internal static class LocalizationSetIndexBackfill
{
    private const int BatchSize = 500;

    public static async Task RunAsync(ISession session)
    {
        var lastId = 0L;
        while (true)
        {
            var ids = (await session.QueryIndex<ContentItemIndex>(index => index.DocumentId > lastId)
                .OrderBy(index => index.DocumentId)
                .Take(BatchSize)
                .ListAsync())
                .Select(index => index.DocumentId)
                .ToArray();

            if (ids.Length == 0)
            {
                break;
            }

            lastId = ids[^1];

            var indexed = (await session.QueryIndex<LocalizationSetIndex>(index => index.DocumentId.IsIn(ids)).ListAsync())
                .Select(index => index.DocumentId)
                .ToHashSet();

            var missing = ids.Where(id => !indexed.Contains(id)).ToArray();
            if (missing.Length == 0)
            {
                continue;
            }

            var items = await session.GetAsync<ContentItem>(missing);
            foreach (var item in items)
            {
                await session.SaveAsync(item);
            }

            await session.FlushAsync();
            session.Detach(items);
        }
    }
}