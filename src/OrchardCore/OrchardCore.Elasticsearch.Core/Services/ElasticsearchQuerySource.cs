using System.Text.Encodings.Web;
using System.Text.Json.Nodes;
using Fluid;
using Fluid.Values;
using Microsoft.Extensions.Options;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Entities;
using OrchardCore.Indexing;
using OrchardCore.Indexing.Core;
using OrchardCore.Indexing.Core.Models;
using OrchardCore.Liquid;
using OrchardCore.Queries;
using OrchardCore.Elasticsearch.Models;
using YesSql;
using YesSql.Services;

namespace OrchardCore.Elasticsearch.Core.Services;

public sealed class ElasticsearchQuerySource : IQuerySource
{
    public const string SourceName = ElasticsearchConstants.ProviderName;

    private readonly ElasticsearchQueryService _queryService;
    private readonly ILiquidTemplateManager _liquidTemplateManager;
    private readonly IIndexProfileStore _indexProfileStore;
    private readonly ISession _session;
    private readonly JavaScriptEncoder _javaScriptEncoder;
    private readonly TemplateOptions _templateOptions;

    public ElasticsearchQuerySource(
        ElasticsearchQueryService queryService,
        ILiquidTemplateManager liquidTemplateManager,
        IIndexProfileStore indexProfileStore,
        ISession session,
        JavaScriptEncoder javaScriptEncoder,
        IOptions<TemplateOptions> templateOptions)
    {
        _queryService = queryService;
        _liquidTemplateManager = liquidTemplateManager;
        _indexProfileStore = indexProfileStore;
        _session = session;
        _javaScriptEncoder = javaScriptEncoder;
        _templateOptions = templateOptions.Value;
    }

    public string Name
        => SourceName;

    public async Task<IQueryResults> ExecuteQueryAsync(Query query, IDictionary<string, object> parameters)
    {
        var elasticQueryResults = new ElasticsearchQueryResults()
        {
            // We always return an empty collection if the bottom lines queries have no results.
            Items = [],
        };

        if (!query.TryGet<ElasticsearchQueryMetadata>(out var metadata) || string.IsNullOrEmpty(metadata.Index))
        {
            return elasticQueryResults;
        }

        var tokenizedContent = await _liquidTemplateManager.RenderStringAsync(metadata.Template, _javaScriptEncoder, parameters.Select(x => new KeyValuePair<string, FluidValue>(x.Key, FluidValue.Create(x.Value, _templateOptions))));

        var index = await _indexProfileStore.FindByNameAsync(metadata.Index);

        if (index is null || index.ProviderName != ElasticsearchConstants.ProviderName)
        {
            return elasticQueryResults;
        }

        var docs = await _queryService.SearchAsync(index, tokenizedContent);
        elasticQueryResults.Count = docs.Count;

        if (elasticQueryResults.Count == 0 || docs.TopDocs == null || docs.TopDocs.Count == 0)
        {
            return elasticQueryResults;
        }

        if (query.ReturnContentItems)
        {
            var topDocs = docs.TopDocs.Where(x => x != null).ToList();

            if (topDocs.Count > 0)
            {
                var hitIdentifiers = new List<(bool IsVersionId, string Id)>(topDocs.Count);
                var versionIds = new HashSet<string>();
                var contentItemIds = new HashSet<string>();

                foreach (var topDoc in topDocs)
                {
                    if (topDoc.Value.TryGetPropertyValue(nameof(ContentItem.ContentItemVersionId), out var versionIdNode) &&
                        versionIdNode is JsonValue versionIdValue &&
                        versionIdValue.TryGetValue<string>(out var versionId) &&
                        !string.IsNullOrEmpty(versionId))
                    {
                        hitIdentifiers.Add((true, versionId));
                        versionIds.Add(versionId);
                    }
                    else if (topDoc.Value.TryGetPropertyValue(nameof(ContentItem.ContentItemId), out var contentItemIdNode) &&
                        contentItemIdNode is JsonValue contentItemIdValue &&
                        contentItemIdValue.TryGetValue<string>(out var contentItemId) &&
                        !string.IsNullOrEmpty(contentItemId))
                    {
                        // When _source is disabled or omits ContentItemVersionId, fall back to ContentItemId.
                        hitIdentifiers.Add((false, contentItemId));
                        contentItemIds.Add(contentItemId);
                    }
                    else if (index.Type == IndexingConstants.ContentsIndexSource && !string.IsNullOrEmpty(topDoc.Id))
                    {
                        // A '_source' filter can leave out both IDs; the '_id' of a content index is the ContentItemId.
                        hitIdentifiers.Add((false, topDoc.Id));
                        contentItemIds.Add(topDoc.Id);
                    }
                }

                Dictionary<string, ContentItem> itemsByVersionId = null;
                if (versionIds.Count > 0)
                {
                    var versionItems = await _session.Query<ContentItem, ContentItemIndex>(x => x.ContentItemVersionId.IsIn(versionIds)).ListAsync();
                    if (versionItems.Count > 0)
                    {
                        itemsByVersionId = versionItems.DistinctBy(x => x.ContentItemVersionId).ToDictionary(x => x.ContentItemVersionId);
                    }
                }

                Dictionary<string, ContentItem> itemsByContentItemId = null;
                if (contentItemIds.Count > 0)
                {
                    var indexLatest = index.TryGet<ContentIndexMetadata>(out var contentIndexMetadata) && contentIndexMetadata.IndexLatest;
                    var fallbackItems = indexLatest
                        ? await _session.Query<ContentItem, ContentItemIndex>(x => x.Latest && x.ContentItemId.IsIn(contentItemIds)).ListAsync()
                        : await _session.Query<ContentItem, ContentItemIndex>(x => x.Published && x.ContentItemId.IsIn(contentItemIds)).ListAsync();
                    if (fallbackItems.Count > 0)
                    {
                        itemsByContentItemId = fallbackItems.DistinctBy(x => x.ContentItemId).ToDictionary(x => x.ContentItemId);
                    }
                }

                if (itemsByVersionId is not null || itemsByContentItemId is not null)
                {
                    var orderedItems = new List<ContentItem>(hitIdentifiers.Count);

                    // Reorder the result to preserve the order from the Elasticsearch query.
                    foreach (var (isVersionId, id) in hitIdentifiers)
                    {
                        var lookup = isVersionId ? itemsByVersionId : itemsByContentItemId;
                        if (lookup is not null && lookup.TryGetValue(id, out var item))
                        {
                            orderedItems.Add(item);
                        }
                    }

                    elasticQueryResults.Items = orderedItems.ToArray();
                }
            }
        }
        else
        {
            var results = new List<JsonObject>();

            foreach (var document in docs.TopDocs)
            {
                results.Add(new JsonObject(document.Value
                    .Where(x => x.Value is not null)
                    .Select(x => KeyValuePair.Create(x.Key, x.Value.DeepClone()))));
            }

            elasticQueryResults.Items = results;
        }

        return elasticQueryResults;
    }
}
