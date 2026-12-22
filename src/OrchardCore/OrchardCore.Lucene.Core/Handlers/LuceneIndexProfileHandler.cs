using System.ComponentModel.DataAnnotations;
using System.Text.Json.Nodes;
using Lucene.Net.Util;
using Microsoft.Extensions.Localization;
using OrchardCore.ContentManagement;
using OrchardCore.Entities;
using OrchardCore.Indexing.Core.Handlers;
using OrchardCore.Indexing.Models;
using OrchardCore.Infrastructure.Entities;
using OrchardCore.Lucene.Models;

namespace OrchardCore.Lucene.Core.Handlers;

public sealed class LuceneIndexProfileHandler : IndexProfileHandlerBase
{
    internal readonly IStringLocalizer S;

    public LuceneIndexProfileHandler(IStringLocalizer<LuceneIndexProfileHandler> stringLocalizer)
    {
        S = stringLocalizer;
    }

    public override Task ValidatingAsync(ValidatingContext<IndexProfile> context)
    {
        if (!CanHandle(context.Model))
        {
            return Task.CompletedTask;
        }

        // An empty name is already reported by the default handler.
        if (!string.IsNullOrWhiteSpace(context.Model.IndexName) && !LuceneIndexStore.IsValidIndexName(context.Model.IndexName))
        {
            context.Result.Fail(new ValidationResult(S["The index name can't only contain dots and spaces, such as '.' or '..'."], [nameof(IndexProfile.IndexName)]));
        }
        else if (!string.IsNullOrWhiteSpace(context.Model.IndexFullName) && !LuceneIndexStore.IsValidIndexName(context.Model.IndexFullName))
        {
            context.Result.Fail(new ValidationResult(S["The index full name can't only contain dots and spaces, such as '.' or '..'."], [nameof(IndexProfile.IndexName)]));
        }

        return Task.CompletedTask;
    }

    public override Task InitializingAsync(InitializingContext<IndexProfile> context)
        => PopulateAsync(context.Model, context.Data);

    public override Task UpdatingAsync(UpdatingContext<IndexProfile> context)
        => PopulateAsync(context.Model, context.Data);

    private static Task PopulateAsync(IndexProfile index, JsonNode data)
    {
        if (!CanHandle(index))
        {
            return Task.CompletedTask;
        }

        var LuceneMetadata = index.GetOrCreate<LuceneIndexMetadata>();

        var analyzerName = data[nameof(LuceneMetadata.AnalyzerName)]?.GetValue<string>();

        if (!string.IsNullOrEmpty(analyzerName))
        {
            LuceneMetadata.AnalyzerName = analyzerName;
        }

        var storeSourceData = data[nameof(LuceneMetadata.StoreSourceData)]?.GetValue<bool>();

        if (storeSourceData.HasValue)
        {
            LuceneMetadata.StoreSourceData = storeSourceData.Value;
        }

        index.Put(LuceneMetadata);

        var query = index.GetOrCreate<LuceneIndexDefaultQueryMetadata>();
        if (data[nameof(query.QueryAnalyzerName)] is { } queryAnalyzer)
        {
            query.QueryAnalyzerName = queryAnalyzer.GetValue<string>();
        }
        if (data[nameof(query.AllowLuceneQueries)] is { } allowQueries)
        {
            query.AllowLuceneQueries = allowQueries.GetValue<bool>();
        }
        if (data[nameof(query.DefaultVersion)] is { } version)
        {
            query.DefaultVersion = version.ToObject<LuceneVersion>();
        }
        if (data[nameof(query.DefaultSearchFields)] is JsonArray fields)
        {
            // Definition updates replace selected fields; generic property merging appends arrays.
            query.DefaultSearchFields = fields.Select(field => field.GetValue<string>()).ToArray();
        }
        index.Put(query);

        return Task.CompletedTask;
    }

    private static bool CanHandle(IndexProfile index)
    {
        return string.Equals(LuceneConstants.ProviderName, index.ProviderName, StringComparison.OrdinalIgnoreCase);
    }
}
