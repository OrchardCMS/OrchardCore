using System.Collections;
using Microsoft.Extensions.Localization;
using OrchardCore.Admin;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Records;
using OrchardCore.ContentTypes;
using OrchardCore.Localization.Data;
using YesSql;

namespace OrchardCore.Contents.Services;

internal sealed class ContentTypeGroupingProvider : IContentsAdminListGroupingProvider
{
    private readonly IContentDefinitionManager _definitions;
    private readonly IDataLocalizer D;
    private readonly IStringLocalizer S;

    public ContentTypeGroupingProvider(IContentDefinitionManager definitions, IDataLocalizer dataLocalizer, IStringLocalizer<ContentTypeGroupingProvider> localizer)
    {
        _definitions = definitions;
        D = dataLocalizer;
        S = localizer;
    }

    public string Name => "ContentType";
    public LocalizedString DisplayName => S["Content type"];

    public IQuery<ContentItem> OrderByGroup(IQuery<ContentItem> query)
        => query.With<ContentItemIndex>().OrderBy(x => x.ContentType);

    public async Task<IReadOnlyList<AdminListGroup>> GroupAsync(IEnumerable source, CancellationToken cancellationToken = default)
    {
        var groups = new List<AdminListGroup>();
        foreach (var group in source.Cast<ContentItem>().GroupBy(item => item.ContentType, StringComparer.Ordinal))
        {
            var definition = await _definitions.GetTypeDefinitionAsync(group.Key);
            groups.Add(new AdminListGroup
            {
                Key = group.Key,
                Title = D[definition?.DisplayName ?? group.Key, DataLocalizationContext.ContentType].Value,
                Source = group.ToArray(),
            });
        }

        return groups;
    }
}