using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrchardCore.Indexing.Models;
using OrchardCore.Locking;
using OrchardCore.Locking.Distributed;
using OrchardCore.Modules;

namespace OrchardCore.Indexing.Core;

public abstract class NamedIndexingService
{
    protected readonly string Name;
    protected readonly ILogger Logger;

    private readonly IIndexProfileStore _indexProfileStore;
    private readonly IIndexingTaskManager _indexingTaskManager;
    private readonly IEnumerable<IDocumentIndexHandler> _documentIndexHandlers;
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Gets the batch size for indexing operations. Can be overridden by derived classes to tune batch sizing.
    /// </summary>
    protected virtual int BatchSize => 100;

    protected NamedIndexingService(
        string name,
        IIndexProfileStore indexProfileStore,
        IIndexingTaskManager indexingTaskManager,
        IEnumerable<IDocumentIndexHandler> documentIndexHandlers,
        IServiceProvider serviceProvider,
        ILogger logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Name = name;
        _indexProfileStore = indexProfileStore;
        _indexingTaskManager = indexingTaskManager;
        _documentIndexHandlers = documentIndexHandlers;
        _serviceProvider = serviceProvider;
        Logger = logger;
    }

    public async Task ProcessRecordsForAllIndexesAsync()
    {
        var indexProfiles = await _indexProfileStore.GetByTypeAsync(Name);

        await ProcessRecordsAsync(indexProfiles, CancellationToken.None);
    }

    /// <summary>
    /// Updates the given indexes with the indexing tasks they didn't process yet.
    /// </summary>
    /// <param name="indexIds">The identifiers of the indexes to update.</param>
    /// <param name="cancellationToken">A token that stops the update between two batches. The batches that were processed
    /// are kept, and the next update starts after them.</param>
    public async Task ProcessRecordsAsync(IEnumerable<string> indexIds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(indexIds);

        if (!indexIds.Any())
        {
            return;
        }

        var indexProfiles = await _indexProfileStore.GetByTypeAsync(Name);

        await ProcessRecordsAsync(indexProfiles.Where(x => indexIds.Contains(x.Id)), cancellationToken);
    }

    /// <summary>
    /// Returns whether one of the given indexes has indexing tasks it didn't process yet, without processing them.
    /// An index whose provider is not available, or that doesn't exist, is ignored.
    /// </summary>
    /// <param name="indexIds">The identifiers of the indexes to check.</param>
    public async Task<bool> HasPendingTasksAsync(IEnumerable<string> indexIds)
    {
        ArgumentNullException.ThrowIfNull(indexIds);

        if (!indexIds.Any())
        {
            return false;
        }

        var indexProfiles = (await _indexProfileStore.GetByTypeAsync(Name)).Where(x => indexIds.Contains(x.Id));
        var lastTaskId = long.MaxValue;

        // Find the lowest task id that was processed.
        foreach (var indexProfile in indexProfiles)
        {
            var documentIndexManager = _serviceProvider.GetKeyedService<IDocumentIndexManager>(indexProfile.ProviderName);
            var indexManager = _serviceProvider.GetKeyedService<IIndexManager>(indexProfile.ProviderName);

            if (documentIndexManager is null || indexManager is null || !await indexManager.ExistsAsync(indexProfile.IndexFullName))
            {
                continue;
            }

            lastTaskId = Math.Min(lastTaskId, await documentIndexManager.GetLastTaskIdAsync(indexProfile));
        }

        if (lastTaskId == long.MaxValue)
        {
            return false;
        }

        return (await _indexingTaskManager.GetIndexingTasksAsync(lastTaskId, 1, Name)).Any();
    }

    private async Task ProcessRecordsAsync(IEnumerable<IndexProfile> indexProfiles, CancellationToken cancellationToken)
    {
        if (!indexProfiles.Any())
        {
            return;
        }

        var tracker = new Dictionary<string, IndexProfileEntryContext>();

        var documentIndexManagers = new Dictionary<string, IDocumentIndexManager>();
        var indexManagers = new Dictionary<string, IIndexManager>();

        var lastTaskId = long.MaxValue;

        var distributedLock = _serviceProvider.GetRequiredService<IDistributedLock>();
        var lockers = new List<ILocker>();

        try
        {
            // Find the lowest task id to process.
            foreach (var indexProfile in indexProfiles)
            {
                if (indexProfile.Type != Name)
                {
                    // Skip indexes that are not content indexes.
                    continue;
                }

                if (!documentIndexManagers.TryGetValue(indexProfile.ProviderName, out var documentIndexManager))
                {
                    documentIndexManager = _serviceProvider.GetKeyedService<IDocumentIndexManager>(indexProfile.ProviderName);

                    if (documentIndexManager is null)
                    {
                        Logger.LogWarning("Unable to find an implementation of {Implementation} for the provider '{ProviderName}'", nameof(IDocumentIndexManager), indexProfile.ProviderName);

                        continue;
                    }

                    documentIndexManagers.Add(indexProfile.ProviderName, documentIndexManager);
                }

                if (!indexManagers.TryGetValue(indexProfile.ProviderName, out var indexManager))
                {
                    indexManager = _serviceProvider.GetKeyedService<IIndexManager>(indexProfile.ProviderName);

                    if (indexManager is null)
                    {
                        Logger.LogWarning("Unable to find an implementation of {Implementation} for the provider '{ProviderName}'", nameof(IIndexManager), indexProfile.ProviderName);

                        continue;
                    }

                    indexManagers.Add(indexProfile.ProviderName, indexManager);
                }

                if (!await indexManager.ExistsAsync(indexProfile.IndexFullName))
                {
                    Logger.LogWarning("The index '{IndexName}' does not exist for the provider '{ProviderName}'.", indexProfile.IndexName, indexProfile.ProviderName);

                    continue;
                }

                var taskId = await documentIndexManager.GetLastTaskIdAsync(indexProfile);
                lastTaskId = Math.Min(lastTaskId, taskId);
                tracker.Add(indexProfile.Id, new IndexProfileEntryContext(indexProfile, documentIndexManager, taskId));

                (var locker, var isLocked) = await distributedLock.TryAcquireLockAsync($"IndexingService-{indexProfile.Id}", TimeSpan.FromSeconds(3), TimeSpan.FromMinutes(15));

                if (!isLocked)
                {
                    documentIndexManagers.Remove(indexProfile.ProviderName);
                    indexManagers.Remove(indexProfile.ProviderName);
                    tracker.Remove(indexProfile.Id);

                    Logger.LogWarning("The index {Name} is already being indexed. Skipping", indexProfile.Name);

                    continue;
                }

                lockers.Add(locker);
            }

            if (tracker.Count == 0)
            {
                return;
            }

            // The indexes with changes that failed. The next batches are processed too, but the last task id of these indexes
            // doesn't move forward, so that the next run processes the tasks of these changes again.
            var failedDeletionIndexIds = new HashSet<string>();
            var failedUpdateIndexIds = new HashSet<string>();

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                List<RecordIndexingTask> currentBatch = null;
                var batchProcessedSuccessfully = false;

                try
                {
                    // Load the next batch of tasks.
                    currentBatch = (await _indexingTaskManager.GetIndexingTasksAsync(lastTaskId, BatchSize, Name)).ToList();

                    if (currentBatch.Count == 0)
                    {
                        break;
                    }

                    // Group the documents by index to batch update them, then by record. The tasks are sorted, so only the
                    // last one of a record counts. A record without a document has to be removed from the index.
                    var documentsByIndex = tracker.Values.ToDictionary(x => x.IndexProfile.Id, _ => new Dictionary<string, DocumentIndex>());

                    await BeforeProcessingTasksAsync(currentBatch, tracker.Values);

                    foreach (var entry in tracker.Values)
                    {
                        foreach (var task in currentBatch)
                        {
                            if (task.Id <= entry.LastTaskId)
                            {
                                continue;
                            }

                            try
                            {
                                documentsByIndex[entry.IndexProfile.Id][task.RecordId] = await BuildDocumentAsync(entry, task);
                            }
                            catch (Exception ex)
                            {
                                // Log the error but continue processing remaining tasks
                                Logger.LogError(ex, "Error processing indexing task {TaskId} for index {IndexName}. Continuing with remaining tasks.", task.Id, entry.IndexProfile.Name);
                            }
                        }
                    }

                    lastTaskId = currentBatch.Last().Id;
                    batchProcessedSuccessfully = true;

                    foreach (var (indexId, documents) in documentsByIndex)
                    {
                        if (documents.Count == 0)
                        {
                            continue;
                        }

                        var trackerEntry = tracker[indexId];

                        try
                        {
                            var removedDocumentIds = documents.Where(x => x.Value is null).Select(x => x.Key).ToArray();

                            if (removedDocumentIds.Length > 0 && !await DeleteDocumentsAsync(trackerEntry, removedDocumentIds))
                            {
                                failedDeletionIndexIds.Add(indexId);
                            }

                            var updatedDocuments = documents.Values.Where(x => x is not null).ToArray();

                            if (updatedDocuments.Length > 0)
                            {
                                failedUpdateIndexIds.Add(indexId);

                                // AddOrUpdateDocumentsAsync is an upsert operation that handles both adding new documents
                                // and updating existing ones. Implementations should handle any necessary deletions internally.
                                if (!await trackerEntry.DocumentIndexManager.AddOrUpdateDocumentsAsync(trackerEntry.IndexProfile, updatedDocuments))
                                {
                                    continue;
                                }

                                // The provider accepts updates, so it rejected the documents of the previous batches that
                                // failed, if any, and would reject them again. Don't process these batches in each run.
                                failedUpdateIndexIds.Remove(indexId);
                            }

                            if (!failedDeletionIndexIds.Contains(indexId) && !failedUpdateIndexIds.Contains(indexId))
                            {
                                await trackerEntry.DocumentIndexManager.SetLastTaskIdAsync(trackerEntry.IndexProfile, lastTaskId);
                            }
                        }
                        catch (Exception ex)
                        {
                            // Log the error but continue processing remaining indexes
                            Logger.LogError(ex, "Error updating documents for index {IndexName}. Continuing with remaining indexes.", trackerEntry.IndexProfile.Name);
                        }
                    }
                }
                catch (Exception ex)
                {
                    // Log batch processing error and continue with next batch if possible
                    Logger.LogError(ex, "Error processing batch of indexing tasks. Attempting to continue with next batch.");

                    // Move to next batch only if we haven't already updated lastTaskId and we successfully loaded tasks
                    if (!batchProcessedSuccessfully && currentBatch != null && currentBatch.Count > 0)
                    {
                        lastTaskId = currentBatch.Last().Id;

                        // The batch can contain deletions, which would never be processed if the last task id moved past them.
                        failedDeletionIndexIds.UnionWith(tracker.Values.Where(x => x.LastTaskId < lastTaskId).Select(x => x.IndexProfile.Id));
                    }
                    else if (currentBatch == null || currentBatch.Count == 0)
                    {
                        // If we couldn't load tasks, break the loop to avoid infinite retry
                        break;
                    }
                }
            }
        }
        finally
        {
            foreach (var locker in lockers)
            {
                await locker.DisposeAsync();
            }
        }
    }

    private async Task<DocumentIndex> BuildDocumentAsync(IndexProfileEntryContext entry, RecordIndexingTask task)
    {
        var buildIndexContext = await GetBuildDocumentIndexAsync(entry, task);

        if (buildIndexContext is null)
        {
            return null;
        }

        await _documentIndexHandlers.InvokeAsync(x => x.BuildIndexAsync(buildIndexContext), Logger);

        return await ShouldTrackDocumentAsync(buildIndexContext, entry, task)
            ? buildIndexContext.DocumentIndex
            : null;
    }

    private async Task<bool> DeleteDocumentsAsync(IndexProfileEntryContext entry, string[] documentIds)
    {
        try
        {
            return await entry.DocumentIndexManager.DeleteDocumentsAsync(entry.IndexProfile, documentIds);
        }
        catch (Exception ex)
        {
            // Log the error but still add or update the other documents of the batch
            Logger.LogError(ex, "Error deleting documents from index {IndexName}.", entry.IndexProfile.Name);

            return false;
        }
    }

    /// <summary>
    /// Gets the context to build the document of the record of a task.
    /// </summary>
    /// <param name="entry">The index to update.</param>
    /// <param name="task">The task to process.</param>
    /// <returns>
    /// The context to build the document, or <see langword="null"/> when the record doesn't belong in the index, for example
    /// because it was deleted. The document whose id is <see cref="RecordIndexingTask.RecordId"/> is then removed from the index.
    /// </returns>
    protected abstract Task<BuildDocumentIndexContext> GetBuildDocumentIndexAsync(IndexProfileEntryContext entry, RecordIndexingTask task);

    /// <summary>
    /// Returns whether a document that was built belongs in the index.
    /// </summary>
    /// <param name="buildIndexContext">The context that built the document.</param>
    /// <param name="entry">The index to update.</param>
    /// <param name="task">The task to process.</param>
    /// <returns>
    /// <see langword="true"/> to add or update the document, or <see langword="false"/> to remove the document whose id is
    /// <see cref="RecordIndexingTask.RecordId"/> from the index.
    /// </returns>
    protected virtual ValueTask<bool> ShouldTrackDocumentAsync(BuildDocumentIndexContext buildIndexContext, IndexProfileEntryContext entry, RecordIndexingTask task)
        => ValueTask.FromResult(true);

    protected virtual Task BeforeProcessingTasksAsync(IEnumerable<RecordIndexingTask> tasks, IEnumerable<IndexProfileEntryContext> contexts)
        => Task.CompletedTask;
}
