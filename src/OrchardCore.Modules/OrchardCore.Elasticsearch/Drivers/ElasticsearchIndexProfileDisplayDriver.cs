using System.Text;
using Elastic.Clients.Elasticsearch;
using Elastic.Clients.Elasticsearch.Mapping;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using OrchardCore.Contents.Indexing;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Elasticsearch.Core;
using OrchardCore.Entities;
using OrchardCore.Indexing.Models;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.Elasticsearch.Core.Models;
using OrchardCore.Elasticsearch.ViewModels;

namespace OrchardCore.Elasticsearch.Drivers;

internal sealed class ElasticsearchIndexProfileDisplayDriver : DisplayDriver<IndexProfile>
{
    private readonly ElasticsearchOptions _elasticsearchOptions;
    private readonly ElasticsearchClient _elasticsearchClient;

    internal readonly IStringLocalizer S;

    public ElasticsearchIndexProfileDisplayDriver(
        ElasticsearchClient elasticsearchClient,
        IOptions<ElasticsearchOptions> elasticsearchOptions,
        IStringLocalizer<ElasticsearchIndexProfileDisplayDriver> stringLocalizer)
    {
        _elasticsearchOptions = elasticsearchOptions.Value;
        _elasticsearchClient = elasticsearchClient;
        S = stringLocalizer;
    }

    public override IDisplayResult Display(IndexProfile index, BuildDisplayContext context)
    {
        if (index.ProviderName != ElasticsearchConstants.ProviderName)
        {
            return null;
        }

        return View("ElasticsearchIndexProfile_ActionsMenuItems_SummaryAdmin", index)
            .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "ActionsMenu:4")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "ActionsMenu:4");
    }

    public override IDisplayResult Edit(IndexProfile indexProfile, BuildEditorContext context)
    {
        if (indexProfile.ProviderName != ElasticsearchConstants.ProviderName)
        {
            return null;
        }

        var data = Initialize<ElasticsearchIndexProfileViewModel>("ElasticsearchIndexProfile_Edit", model =>
        {
            var metadata = indexProfile.GetOrCreate<ElasticsearchIndexMetadata>();

            model.StoreSourceData = metadata.StoreSourceData;
            model.AnalyzerName = metadata.AnalyzerName ?? ElasticsearchConstants.DefaultAnalyzer;
            model.Analyzers = _elasticsearchOptions.Analyzers.Select(x => new SelectListItem(x.Key, x.Key));
        }).Location(l => l.Zone("Content", "5").Card(ElasticsearchLocalizationSources.IndexSettings, "30"));

        var queryData = Initialize<ElasticsearchDefaultQueryViewModel>("ElasticsearchQuerySettings_Edit", model =>
        {
            var queryMetadata = indexProfile.GetOrCreate<ElasticsearchDefaultQueryMetadata>();

            model.SearchType = queryMetadata.SearchType;
            model.DefaultQuery = queryMetadata.DefaultQuery;
            model.QueryAnalyzerName = queryMetadata.QueryAnalyzerName ?? ElasticsearchConstants.DefaultAnalyzer;
            model.Analyzers = _elasticsearchOptions.Analyzers.Select(x => new SelectListItem(x.Key, x.Key));
            model.SearchTypes =
            [
                new(S["Multi-Match Query (Default)"], string.Empty),
                new(S["Query String Query"], ElasticsearchConstants.QueryStringSearchType),
                new(S["Custom Query"], ElasticsearchConstants.CustomSearchType),
            ];

            var metadata = indexProfile.GetOrCreate<ElasticsearchIndexMetadata>();

            IDictionary<PropertyName, IProperty> properties = metadata.IndexMappings?.Mapping?.Properties;

            if (properties is null || properties.Count == 0)
            {
                model.DefaultSearchFields = [];
            }
            else
            {
                model.DefaultSearchFields = metadata.IndexMappings.GetFieldPaths()
                    .Select(propertyName => new SelectListItem
                    {
                        Text = propertyName,
                        Value = propertyName,
                        Selected = queryMetadata.DefaultSearchFields?.Contains(propertyName) ?? false ||
                        (context.IsNew && propertyName == ContentIndexingConstants.FullTextKey),
                    }).OrderBy(x => x.Text)
                    .ToArray();
            }
        }).Location(l => l.Zone("Content", "10").Card(ElasticsearchLocalizationSources.DefaultQuery, "40"));

        return Combine(data, queryData);
    }

    public override async Task<IDisplayResult> UpdateAsync(IndexProfile indexProfile, UpdateEditorContext context)
    {
        if (indexProfile.ProviderName != ElasticsearchConstants.ProviderName)
        {
            return null;
        }

        var model = new ElasticsearchIndexProfileViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        var metadata = indexProfile.GetOrCreate<ElasticsearchIndexMetadata>();

        metadata.StoreSourceData = model.StoreSourceData;
        metadata.AnalyzerName = model.AnalyzerName;

        if (string.IsNullOrEmpty(metadata.AnalyzerName))
        {
            metadata.AnalyzerName = ElasticsearchConstants.DefaultAnalyzer;
        }

        indexProfile.Put(metadata);

        var queryModel = new ElasticsearchDefaultQueryViewModel();

        await context.Updater.TryUpdateModelAsync(queryModel, Prefix);

        var queryMetadata = new ElasticsearchDefaultQueryMetadata
        {
            QueryAnalyzerName = queryModel.QueryAnalyzerName ?? ElasticsearchConstants.DefaultAnalyzer,
            DefaultQuery = queryModel.DefaultQuery,
            SearchType = queryModel.SearchType,
            DefaultSearchFields = queryModel.DefaultSearchFields?.Where(x => x.Selected)?.Select(x => x.Value).ToArray(),
        };

        if (queryModel.SearchType == ElasticsearchConstants.CustomSearchType)
        {
            var query = queryModel.DefaultQuery?.Trim();

            if (string.IsNullOrEmpty(query))
            {
                context.Updater.ModelState.AddModelError(Prefix, nameof(queryModel.DefaultQuery), S["The default query field is required when using a custom search type."]);
            }
            else
            {
                using var stream = new MemoryStream(Encoding.UTF8.GetBytes(query));

                try
                {
                    await _elasticsearchClient.RequestResponseSerializer.DeserializeAsync<SearchRequest>(stream);

                    queryMetadata.DefaultQuery = query;
                }
                catch
                {
                    context.Updater.ModelState.AddModelError(Prefix, nameof(queryModel.DefaultQuery), S["The default query field is not a valid Elasticsearch query."]);
                }
            }
        }

        indexProfile.Put(queryMetadata);

        return Edit(indexProfile, context);
    }
}
