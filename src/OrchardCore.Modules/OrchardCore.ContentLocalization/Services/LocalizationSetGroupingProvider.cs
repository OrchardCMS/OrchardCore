using System.Collections;
using Microsoft.Extensions.Localization;
using OrchardCore.Admin;
using OrchardCore.ContentLocalization.Indexes;
using OrchardCore.ContentLocalization.Models;
using OrchardCore.ContentManagement;
using OrchardCore.Contents.Services;
using YesSql;

namespace OrchardCore.ContentLocalization.Services;

internal sealed class LocalizationSetGroupingProvider : IContentsAdminListGroupingProvider
{
    private const string NotLocalizedKey = "none";

    private readonly IStore _store;
    private readonly IStringLocalizer S;

    public LocalizationSetGroupingProvider(IStore store, IStringLocalizer<LocalizationSetGroupingProvider> localizer)
    {
        _store = store;
        S = localizer;
    }

    public string Name => "LocalizationSet";
    public LocalizedString DisplayName => S["Localization set"];

    // Every content item has a record, with no localization set when it isn't localized, so the join keeps all of them.
    public IQuery<ContentItem> OrderByGroup(IQuery<ContentItem> query)
    {
        var index = query.With<LocalizationSetIndex>();
        var dialect = _store.Configuration.SqlDialect;
        var alias = dialect.QuoteForAliasName(query.GetTypeAlias(typeof(LocalizationSetIndex)));
        var column = dialect.QuoteForColumnName(nameof(LocalizationSetIndex.LocalizationSet));

        // Databases don't agree on where null values are sorted, and the translations come before the items that aren't localized.
        return index
            .OrderBy($"CASE WHEN {alias}.{column} IS NULL THEN 1 ELSE 0 END")
            .ThenBy(x => x.LocalizationSet);
    }

    public Task<IReadOnlyList<AdminListGroup>> GroupAsync(IEnumerable source, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<AdminListGroup>>(source.Cast<ContentItem>()
            .GroupBy(GetKey, StringComparer.Ordinal)
            .Select(group => new AdminListGroup
            {
                Key = group.Key,
                Title = GetTitle(group),
                Source = group.ToArray(),
            }).ToArray());

    private string GetTitle(IGrouping<string, ContentItem> group)
    {
        if (group.Key == NotLocalizedKey)
        {
            return S["Not localized"].Value;
        }

        var title = group.First().DisplayText;

        return string.IsNullOrEmpty(title) ? S["Untitled"].Value : title;
    }

    // The items that aren't localized share a group, and are contiguous as their index records have no localization set.
    private static string GetKey(ContentItem item)
        => item.TryGet<LocalizationPart>(out var part) && !string.IsNullOrEmpty(part.LocalizationSet)
            ? $"set:{part.LocalizationSet}"
            : NotLocalizedKey;
}