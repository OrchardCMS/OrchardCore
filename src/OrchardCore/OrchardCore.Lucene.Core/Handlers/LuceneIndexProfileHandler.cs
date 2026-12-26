using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using OrchardCore.ContentManagement;
using OrchardCore.Entities;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Indexing.Core.Handlers;
using OrchardCore.Indexing.Models;
using OrchardCore.Infrastructure.Entities;
using OrchardCore.Lucene.Models;

namespace OrchardCore.Lucene.Core.Handlers;

public sealed class LuceneIndexProfileHandler : IndexProfileHandlerBase
{
    internal readonly IStringLocalizer S;

    /// <summary>
    /// Initializes a new instance of the <see cref="LuceneIndexProfileHandler"/> class.
    /// </summary>
    /// <remarks>
    /// Kept for compatibility with 3.0.1. The missing services are resolved from the current shell scope.
    /// </remarks>
    public LuceneIndexProfileHandler()
        : this(
            ShellScope.Services?.GetRequiredService<IStringLocalizer<LuceneIndexProfileHandler>>())
    {
    }

    [ActivatorUtilitiesConstructor]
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
    {
        if (!CanHandle(context.Model))
        {
            return Task.CompletedTask;
        }

        var LuceneMetadata = context.Model.GetOrCreate<LuceneIndexMetadata>();

        var analyzerName = context.Data[nameof(LuceneMetadata.AnalyzerName)]?.GetValue<string>();

        if (!string.IsNullOrEmpty(analyzerName))
        {
            LuceneMetadata.AnalyzerName = analyzerName;
        }

        var storeSourceData = context.Data[nameof(LuceneMetadata.StoreSourceData)]?.GetValue<bool>();

        if (storeSourceData.HasValue)
        {
            LuceneMetadata.StoreSourceData = storeSourceData.Value;
        }

        context.Model.Put(LuceneMetadata);

        return Task.CompletedTask;
    }

    private static bool CanHandle(IndexProfile index)
    {
        return string.Equals(LuceneConstants.ProviderName, index.ProviderName, StringComparison.OrdinalIgnoreCase);
    }
}
