using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using OrchardCore.Deployment;
using OrchardCore.Entities;
using OrchardCore.Indexing;
using OrchardCore.Indexing.Core.Models;
using OrchardCore.Indexing.Models;
using OrchardCore.Modules;
using OrchardCore.AzureAI.Models;

namespace OrchardCore.AzureAI.Deployment;

public sealed class AzureAISearchIndexDeploymentSource
    : DeploymentSourceBase<AzureAISearchIndexDeploymentStep>
{
    private readonly IIndexProfileStore _indexStore;
    private readonly IEnumerable<IIndexProfileHandler> _handlers;
    private readonly ILogger _logger;

    public AzureAISearchIndexDeploymentSource(
        IIndexProfileStore indexStore,
        IEnumerable<IIndexProfileHandler> handlers,
        ILogger<AzureAISearchIndexDeploymentSource> logger)
    {
        _indexStore = indexStore;
        _handlers = handlers;
        _logger = logger;
    }

    protected override async Task ProcessAsync(AzureAISearchIndexDeploymentStep step, DeploymentPlanResult result)
    {
        var indexes = await _indexStore.GetByProviderAsync(AzureAISearchConstants.ProviderName);

        var data = new JsonArray();

        var indicesToAdd = step.IncludeAll
            ? indexes.Select(x => x.IndexName).ToArray()
            : step.IndexNames;

        foreach (var index in indexes)
        {
            if (index.IndexName == null || !indicesToAdd.Contains(index.IndexName))
            {
                continue;
            }

            var metadata = index.GetOrCreate<ContentIndexMetadata>();

            var contentTypes = new JsonArray();

            if (metadata.IndexedContentTypes != null)
            {
                foreach (var contentType in metadata.IndexedContentTypes)
                {
                    contentTypes.Add(contentType);
                }
            }

            var indexMetadata = index.GetOrCreate<AzureAISearchIndexMetadata>();

            var indexInfo = new JsonObject()
            {
                { "ProviderName", AzureAISearchConstants.ProviderName },
                { "Type", index.Type },
                { "Name", index.Name },
                { "AnalyzerName", indexMetadata.AnalyzerName },
                { "QueryAnalyzerName", index.GetOrCreate<AzureAISearchDefaultQueryMetadata>().QueryAnalyzerName },
                { "IndexMappings", JArray.FromObject(indexMetadata.IndexMappings ?? []) },
                { "IndexedContentTypes", contentTypes },
                { "Culture", metadata.Culture },
                { "IndexLatest", metadata.IndexLatest },
                { "Properties", index.Properties?.DeepClone() },
            };

            if (indexMetadata.VectorSearchMappings is not null)
            {
                indexInfo[nameof(indexMetadata.VectorSearchMappings)] = JObject.FromObject(indexMetadata.VectorSearchMappings);
            }

            var exportingContext = new IndexProfileExportingContext(index, indexInfo);

            await _handlers.InvokeAsync((handler, context) => handler.ExportingAsync(context), exportingContext, _logger);

            data.Add(indexInfo);
        }

        result.Steps.Add(new JsonObject
        {
            ["name"] = AzureAISearchIndexDeploymentStep.Name,
            ["Indices"] = data,
        });
    }
}
