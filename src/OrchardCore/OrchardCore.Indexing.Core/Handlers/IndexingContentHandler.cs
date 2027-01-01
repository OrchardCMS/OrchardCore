using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrchardCore.ContentLocalization;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Handlers;
using OrchardCore.ContentPreview;
using OrchardCore.Entities;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Indexing.Core.Models;
using OrchardCore.Localization;
using OrchardCore.Modules;

namespace OrchardCore.Indexing.Core.Handlers;

public sealed class IndexingContentHandler : ContentHandlerBase
{
    private const int BatchSize = 100;

    // The content type of each content item that changed in the scope, by content item id.
    private readonly Dictionary<string, string> _contentTypes = [];

    private readonly IHttpContextAccessor _httpContextAccessor;

    public IndexingContentHandler(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public override Task PublishedAsync(PublishContentContext context)
        => AddContentItemAsync(context.ContentItem);

    public override Task CreatedAsync(CreateContentContext context)
        => AddContentItemAsync(context.ContentItem);

    public override Task UpdatedAsync(UpdateContentContext context)
        => AddContentItemAsync(context.ContentItem);

    public override Task RemovedAsync(RemoveContentContext context)
        => AddContentItemAsync(context.ContentItem);

    public override Task DraftSavedAsync(SaveDraftContentContext context)
        => AddContentItemAsync(context.ContentItem);

    public override Task UnpublishedAsync(PublishContentContext context)
        => AddContentItemAsync(context.ContentItem);

    private Task AddContentItemAsync(ContentItem contentItem)
    {
        // Do not index a preview content item.
        if (_httpContextAccessor.HttpContext?.Features.Get<ContentPreviewFeature>()?.Previewing == true)
        {
            return Task.CompletedTask;
        }

        if (contentItem.Id == 0)
        {
            // Ignore that case, when Update is called on a content item which has not been created yet.
            return Task.CompletedTask;
        }

        if (_contentTypes.Count == 0)
        {
            // Using a local variable prevents the lambda from holding a ref on this scoped service.
            var contentTypes = _contentTypes;

            ShellScope.AddDeferredTask(scope => IndexAsync(scope, contentTypes));
        }

        _contentTypes[contentItem.ContentItemId] = contentItem.ContentType;

        return Task.CompletedTask;
    }

    private static async Task IndexAsync(ShellScope scope, Dictionary<string, string> changedContentTypes)
    {
        var services = scope.ServiceProvider;

        var indexStore = services.GetRequiredService<IIndexProfileStore>();

        var indexProfiles = await indexStore.GetByTypeAsync(IndexingConstants.ContentsIndexSource);

        if (!indexProfiles.Any())
        {
            return;
        }

        var contentManager = services.GetRequiredService<IContentManager>();
        var localizationService = services.GetRequiredService<ILocalizationService>();
        var contentItemIndexHandlers = services.GetServices<IDocumentIndexHandler>();

        var logger = services.GetRequiredService<ILogger<IndexingContentHandler>>();

        // Multiple items may have been updated in the same scope, e.g through a recipe.

        var indexedContentTypes = indexProfiles
            .SelectMany(x => x.GetOrCreate<ContentIndexMetadata>().IndexedContentTypes ?? [])
            .ToHashSet();

        var indexedContentItemIds = changedContentTypes
            .Where(x => indexedContentTypes.Contains(x.Value))
            .Select(x => x.Key)
            .ToArray();

        // The version that raised an event isn't always the one to index: when a draft is saved or discarded, the published
        // version stays in the indexes. The changes are committed, so load the current versions, once for all the indexes.
        List<ContentItem> publishedContentItems = null;
        List<ContentItem> latestContentItems = null;

        var cultureAspects = new Dictionary<string, CultureAspect>();

        foreach (var indexProfile in indexProfiles)
        {
            var documentIndexManager = services.GetKeyedService<IDocumentIndexManager>(indexProfile.ProviderName);
            if (documentIndexManager == null)
            {
                logger.LogWarning("No document index manager found for provider '{ProviderName}'.", indexProfile.ProviderName);

                continue;
            }

            var metadata = indexProfile.GetOrCreate<ContentIndexMetadata>();
            var contentTypes = (metadata.IndexedContentTypes ?? []).ToHashSet();
            var documents = new List<ContentItemDocumentIndex>();
            var anyCulture = string.IsNullOrEmpty(metadata.Culture) || metadata.Culture == "any";

            var contentItems = metadata.IndexLatest
                ? latestContentItems ??= await GetContentItemsAsync(contentManager, indexedContentItemIds, VersionOptions.Latest)
                : publishedContentItems ??= await GetContentItemsAsync(contentManager, indexedContentItemIds, VersionOptions.Published);

            foreach (var contentItem in contentItems)
            {
                if (!contentTypes.Contains(contentItem.ContentType))
                {
                    continue;
                }

                if (!anyCulture)
                {
                    if (!cultureAspects.TryGetValue(contentItem.ContentItemVersionId ?? contentItem.ContentItemId, out var cultureAspect))
                    {
                        // A content item without a culture is in the default culture of the site, whatever the culture of
                        // the request.
                        var defaultCulture = CultureInfo.GetCultureInfo(await localizationService.GetDefaultCultureAsync());

                        cultureAspect = await contentManager.PopulateAspectAsync(contentItem, new CultureAspect { Culture = defaultCulture });
                        cultureAspects[contentItem.ContentItemVersionId ?? contentItem.ContentItemId] = cultureAspect;
                    }

                    if (cultureAspect.Culture?.Name != metadata.Culture)
                    {
                        continue;
                    }
                }

                var document = new ContentItemDocumentIndex(contentItem.ContentItemId, contentItem.ContentItemVersionId);

                var buildIndexContext = new BuildDocumentIndexContext(document, contentItem, [contentItem.ContentType], documentIndexManager.GetContentIndexSettings());

                await contentItemIndexHandlers.InvokeAsync(x => x.BuildIndexAsync(buildIndexContext), logger);

                documents.Add(document);
            }

            // Delete the documents of all of the content items that changed in this scope, including the ones that don't
            // belong in the index anymore.
            await documentIndexManager.DeleteDocumentsAsync(indexProfile, changedContentTypes.Keys);

            if (documents.Count > 0)
            {
                // Add the documents of the current versions.
                await documentIndexManager.AddOrUpdateDocumentsAsync(indexProfile, documents);
            }
        }
    }

    private static async Task<List<ContentItem>> GetContentItemsAsync(IContentManager contentManager, string[] contentItemIds, VersionOptions options)
    {
        var contentItems = new List<ContentItem>();

        // The number of parameters of a query is limited.
        foreach (var batch in contentItemIds.Chunk(BatchSize))
        {
            contentItems.AddRange(await contentManager.GetAsync(batch, options));
        }

        return contentItems;
    }
}
