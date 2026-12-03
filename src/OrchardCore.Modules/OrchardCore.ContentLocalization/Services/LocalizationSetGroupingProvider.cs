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
    private readonly IStringLocalizer S;

    public LocalizationSetGroupingProvider(IStringLocalizer<LocalizationSetGroupingProvider> localizer)
    {
        S = localizer;
    }

    public string Name => "LocalizationSet";
    public LocalizedString DisplayName => S["Localization set"];

    // Every content item has a record, with no localization set when it isn't localized, so the join keeps all of them.
    public IQuery<ContentItem> OrderByGroup(IQuery<ContentItem> query)
        => query.With<LocalizationSetIndex>().OrderBy(x => x.LocalizationSet);

    public Task<IReadOnlyList<AdminListGroup>> GroupAsync(IEnumerable source, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<AdminListGroup>>(source.Cast<ContentItem>()
            .GroupBy(GetKey, StringComparer.Ordinal)
            .Select(group =>
            {
                var title = group.First().DisplayText;

                return new AdminListGroup
                {
                    Key = group.Key,
                    Title = string.IsNullOrEmpty(title) ? S["Untitled"].Value : title,
                    Source = group.ToArray(),
                };
            }).ToArray());

    // An item that isn't localized is a group of its own.
    private static string GetKey(ContentItem item)
        => item.TryGet<LocalizationPart>(out var part) && !string.IsNullOrEmpty(part.LocalizationSet)
            ? $"set:{part.LocalizationSet}"
            : $"item:{item.ContentItemVersionId ?? item.ContentItemId}";
}