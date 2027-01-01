using OrchardCore.Indexing;
using OrchardCore.Indexing.Core;
using OrchardCore.Indexing.Models;
using OrchardCore.Locking;
using OrchardCore.Locking.Distributed;

namespace OrchardCore.Tests.Modules.OrchardCore.Indexing;

public sealed class NamedIndexingServiceTests
{
    private const string ProviderName = "Provider";
    private const string SourceName = "Source";

    [Fact]
    public async Task ProcessRecordsAsync_DeleteTask_RemovesDocument()
    {
        var context = new TestContextBuilder();
        var index = context.AddIndex("index", lastTaskId: 0, "deleted", "other");
        context.AddTask("deleted", RecordIndexingTaskTypes.Delete);

        await context.ProcessRecordsAsync();

        Assert.Equal(["other"], index.DocumentIds);
        Assert.Equal(1, index.LastTaskId);
    }

    [Fact]
    public async Task ProcessRecordsAsync_UpdateTaskWithoutDocument_RemovesDocument()
    {
        var context = new TestContextBuilder();
        var index = context.AddIndex("index", lastTaskId: 0, "missing", "untracked", "updated");
        context.Service.UntrackedRecordIds.Add("untracked");
        context.AddRecords("untracked", "updated");
        context.AddTask("missing", RecordIndexingTaskTypes.Update);
        context.AddTask("untracked", RecordIndexingTaskTypes.Update);
        context.AddTask("updated", RecordIndexingTaskTypes.Update);

        await context.ProcessRecordsAsync();

        Assert.Equal(["updated"], index.DocumentIds);
        Assert.Equal(3, index.LastTaskId);
    }

    [Fact]
    public async Task ProcessRecordsAsync_DocumentFailsToBuild_KeepsDocument()
    {
        var context = new TestContextBuilder();
        var index = context.AddIndex("index", lastTaskId: 0, "failing");
        context.AddRecords("failing");
        context.Service.FailingRecordIds.Add("failing");
        context.AddTask("failing", RecordIndexingTaskTypes.Update);

        await context.ProcessRecordsAsync();

        Assert.Equal(["failing"], index.DocumentIds);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public async Task ProcessRecordsAsync_SeveralTasksForOneRecord_AppliesTheLastOne(int batchSize)
    {
        var context = new TestContextBuilder(batchSize);
        var index = context.AddIndex("index", lastTaskId: 0, "created-again", "deleted");
        context.AddRecords("created-again", "deleted");
        context.AddTask("created-again", RecordIndexingTaskTypes.Delete);
        context.AddTask("deleted", RecordIndexingTaskTypes.Update);
        context.AddTask("created-again", RecordIndexingTaskTypes.Update);
        context.AddTask("deleted", RecordIndexingTaskTypes.Delete);

        await context.ProcessRecordsAsync();

        Assert.Equal(["created-again"], index.DocumentIds);
        Assert.Equal(4, index.LastTaskId);
    }

    [Fact]
    public async Task ProcessRecordsAsync_IndexesWithDifferentLastTaskIds_ProcessesOnlyTheTasksOfEachIndex()
    {
        var context = new TestContextBuilder(batchSize: 1);
        var late = context.AddIndex("late", lastTaskId: 0, "first", "second", "third");
        var ahead = context.AddIndex("ahead", lastTaskId: 2, "first", "second", "third");
        context.AddTask("first", RecordIndexingTaskTypes.Delete);
        context.AddTask("second", RecordIndexingTaskTypes.Delete);
        context.AddTask("third", RecordIndexingTaskTypes.Delete);

        await context.ProcessRecordsAsync();

        Assert.Empty(late.DocumentIds);
        Assert.Equal([1, 2, 3], late.LastTaskIds);
        Assert.Equal(["first", "second"], ahead.DocumentIds);
        Assert.Equal([3], ahead.LastTaskIds);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ProcessRecordsAsync_DeletionFails_ProcessesTheTaskAgain(bool throws)
    {
        var context = new TestContextBuilder(batchSize: 1);
        var failing = context.AddIndex("failing", lastTaskId: 0, "updated", "deleted");
        var working = context.AddIndex("working", lastTaskId: 0, "updated", "deleted");
        context.AddRecords("updated", "created");
        context.AddTask("updated", RecordIndexingTaskTypes.Update);
        context.AddTask("deleted", RecordIndexingTaskTypes.Delete);
        context.AddTask("created", RecordIndexingTaskTypes.Update);

        failing.DeletionFailure = throws ? () => throw new InvalidOperationException() : () => false;

        await context.ProcessRecordsAsync();

        // The other changes are applied, but the next run starts from the task that failed.
        Assert.Equal(["created", "deleted", "updated"], failing.DocumentIds);
        Assert.Equal(1, failing.LastTaskId);
        Assert.Equal(["created", "updated"], working.DocumentIds);
        Assert.Equal(3, working.LastTaskId);

        failing.DeletionFailure = null;

        await context.ProcessRecordsAsync();

        Assert.Equal(["created", "updated"], failing.DocumentIds);
        Assert.Equal(3, failing.LastTaskId);
    }

    [Fact]
    public async Task ProcessRecordsAsync_UpdateFails_ProcessesTheTaskAgain()
    {
        var context = new TestContextBuilder(batchSize: 1);
        var index = context.AddIndex("index", lastTaskId: 0, "deleted");
        context.AddRecords("created");
        context.AddTask("created", RecordIndexingTaskTypes.Update);
        context.AddTask("deleted", RecordIndexingTaskTypes.Delete);
        index.RejectedDocumentIds.Add("created");

        await context.ProcessRecordsAsync();

        Assert.Empty(index.DocumentIds);
        Assert.Equal(0, index.LastTaskId);

        index.RejectedDocumentIds.Clear();

        await context.ProcessRecordsAsync();

        Assert.Equal(["created"], index.DocumentIds);
        Assert.Equal(2, index.LastTaskId);
    }

    [Fact]
    public async Task ProcessRecordsAsync_OnlySomeUpdatesFail_ProcessesEachTaskOnce()
    {
        var context = new TestContextBuilder(batchSize: 1);
        var index = context.AddIndex("index", lastTaskId: 0);
        context.AddRecords("rejected", "created");
        context.AddTask("rejected", RecordIndexingTaskTypes.Update);
        context.AddTask("created", RecordIndexingTaskTypes.Update);
        index.RejectedDocumentIds.Add("rejected");

        await context.ProcessRecordsAsync();

        Assert.Equal(["created"], index.DocumentIds);
        Assert.Equal(2, index.LastTaskId);
    }

    [Fact]
    public async Task ProcessRecordsAsync_BatchFails_ProcessesItsTasksAgain()
    {
        var context = new TestContextBuilder(batchSize: 1);
        var index = context.AddIndex("index", lastTaskId: 0, "first", "second");
        context.AddTask("first", RecordIndexingTaskTypes.Delete);
        context.AddTask("second", RecordIndexingTaskTypes.Delete);
        context.Service.FailingBatchTaskId = 1;

        await context.ProcessRecordsAsync();

        Assert.Equal(["first"], index.DocumentIds);
        Assert.Equal(0, index.LastTaskId);

        context.Service.FailingBatchTaskId = null;

        await context.ProcessRecordsAsync();

        Assert.Empty(index.DocumentIds);
        Assert.Equal(2, index.LastTaskId);
    }

    private sealed class TestContextBuilder
    {
        private readonly List<IndexProfile> _indexProfiles = [];
        private readonly List<RecordIndexingTask> _tasks = [];
        private readonly TestDocumentIndexManager _documentIndexManager = new();

        public TestContextBuilder(int batchSize = 100)
        {
            var indexProfileStore = new Mock<IIndexProfileStore>();
            indexProfileStore.Setup(x => x.GetByTypeAsync(SourceName)).ReturnsAsync(_indexProfiles);

            var indexingTaskManager = new Mock<IIndexingTaskManager>();
            indexingTaskManager.Setup(x => x.GetIndexingTasksAsync(It.IsAny<long>(), It.IsAny<int>(), SourceName))
                .ReturnsAsync((long afterTaskId, int count, string _) => _tasks.Where(x => x.Id > afterTaskId).Take(count).ToArray());

            var indexManager = new Mock<IIndexManager>();
            indexManager.Setup(x => x.ExistsAsync(It.IsAny<string>())).ReturnsAsync(true);

            var serviceProvider = new ServiceCollection()
                .AddSingleton<IDistributedLock>(new LocalLock(NullLogger<LocalLock>.Instance))
                .AddKeyedSingleton(ProviderName, indexManager.Object)
                .AddKeyedSingleton<IDocumentIndexManager>(ProviderName, _documentIndexManager)
                .BuildServiceProvider();

            Service = new TestIndexingService(batchSize, indexProfileStore.Object, indexingTaskManager.Object, serviceProvider);
        }

        public TestIndexingService Service { get; }

        public TestIndex AddIndex(string id, long lastTaskId, params string[] documentIds)
        {
            _indexProfiles.Add(new IndexProfile
            {
                Id = id,
                Name = id,
                IndexName = id,
                IndexFullName = id,
                ProviderName = ProviderName,
                Type = SourceName,
            });

            var index = new TestIndex(lastTaskId, documentIds);
            _documentIndexManager.Indexes.Add(id, index);

            return index;
        }

        public void AddRecords(params string[] recordIds)
            => Service.RecordIds.UnionWith(recordIds);

        public void AddTask(string recordId, RecordIndexingTaskTypes type)
            => _tasks.Add(new RecordIndexingTask { Id = _tasks.Count + 1, RecordId = recordId, Category = SourceName, Type = type });

        public Task ProcessRecordsAsync()
            => Service.ProcessRecordsForAllIndexesAsync();
    }

    private sealed class TestIndex
    {
        public TestIndex(long lastTaskId, IEnumerable<string> documentIds)
        {
            LastTaskId = lastTaskId;
            DocumentIds = new SortedSet<string>(documentIds, StringComparer.Ordinal);
        }

        public SortedSet<string> DocumentIds { get; }

        public long LastTaskId { get; private set; }

        // The last task ids set, in order.
        public List<long> LastTaskIds { get; } = [];

        public Func<bool> DeletionFailure { get; set; }

        public HashSet<string> RejectedDocumentIds { get; } = [];

        public void SetLastTaskId(long lastTaskId)
        {
            LastTaskId = lastTaskId;
            LastTaskIds.Add(lastTaskId);
        }
    }

    private sealed class TestDocumentIndexManager : IDocumentIndexManager
    {
        public Dictionary<string, TestIndex> Indexes { get; } = [];

        public Task<bool> AddOrUpdateDocumentsAsync(IndexProfile indexProfile, IEnumerable<DocumentIndex> documents)
        {
            // The providers return 'false' when there is nothing to do.
            if (!documents.Any())
            {
                return Task.FromResult(false);
            }

            var index = Indexes[indexProfile.Id];

            if (documents.Any(x => index.RejectedDocumentIds.Contains(x.Id)))
            {
                return Task.FromResult(false);
            }

            index.DocumentIds.UnionWith(documents.Select(x => x.Id));

            return Task.FromResult(true);
        }

        public Task<bool> DeleteDocumentsAsync(IndexProfile indexProfile, IEnumerable<string> documentIds)
        {
            if (!documentIds.Any())
            {
                return Task.FromResult(false);
            }

            var index = Indexes[indexProfile.Id];

            if (index.DeletionFailure is not null)
            {
                return Task.FromResult(index.DeletionFailure());
            }

            index.DocumentIds.ExceptWith(documentIds);

            return Task.FromResult(true);
        }

        public Task<bool> DeleteAllDocumentsAsync(IndexProfile indexProfile)
            => throw new NotSupportedException();

        public Task<long> GetLastTaskIdAsync(IndexProfile indexProfile)
            => Task.FromResult(Indexes[indexProfile.Id].LastTaskId);

        public Task SetLastTaskIdAsync(IndexProfile indexProfile, long lastTaskId)
        {
            Indexes[indexProfile.Id].SetLastTaskId(lastTaskId);

            return Task.CompletedTask;
        }

        public IContentIndexSettings GetContentIndexSettings()
            => null;
    }

    private sealed class TestIndexingService : NamedIndexingService
    {
        public TestIndexingService(
            int batchSize,
            IIndexProfileStore indexProfileStore,
            IIndexingTaskManager indexingTaskManager,
            IServiceProvider serviceProvider)
            : base(SourceName, indexProfileStore, indexingTaskManager, [], serviceProvider, NullLogger.Instance)
        {
            BatchSize = batchSize;
        }

        protected override int BatchSize { get; }

        public HashSet<string> RecordIds { get; } = [];

        public HashSet<string> UntrackedRecordIds { get; } = [];

        public HashSet<string> FailingRecordIds { get; } = [];

        public long? FailingBatchTaskId { get; set; }

        protected override Task BeforeProcessingTasksAsync(IEnumerable<RecordIndexingTask> tasks, IEnumerable<IndexProfileEntryContext> contexts)
            => tasks.Any(x => x.Id == FailingBatchTaskId)
                ? throw new InvalidOperationException()
                : Task.CompletedTask;

        protected override Task<BuildDocumentIndexContext> GetBuildDocumentIndexAsync(IndexProfileEntryContext entry, RecordIndexingTask task)
        {
            if (FailingRecordIds.Contains(task.RecordId))
            {
                throw new InvalidOperationException();
            }

            if (task.Type != RecordIndexingTaskTypes.Update || !RecordIds.Contains(task.RecordId))
            {
                return Task.FromResult<BuildDocumentIndexContext>(null);
            }

            return Task.FromResult(new BuildDocumentIndexContext(new DocumentIndex(task.RecordId), task.RecordId, [], entry.DocumentIndexManager.GetContentIndexSettings()));
        }

        protected override ValueTask<bool> ShouldTrackDocumentAsync(BuildDocumentIndexContext buildIndexContext, IndexProfileEntryContext entry, RecordIndexingTask task)
            => ValueTask.FromResult(!UntrackedRecordIds.Contains(task.RecordId));
    }
}
