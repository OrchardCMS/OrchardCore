using Lucene.Net.Analysis.Standard;
using Lucene.Net.Documents;
using Lucene.Net.Index;
using Lucene.Net.Store;
using OrchardCore.Environment.Shell;
using OrchardCore.Indexing.Models;
using OrchardCore.Lucene;
using OrchardCore.Lucene.Core;
using OrchardCore.Lucene.Services;
using OrchardCore.Modules;
using Directory = System.IO.Directory;

namespace OrchardCore.Tests.Modules.OrchardCore.Lucene;

public sealed class LuceneIndexStoreTests
{
    [Fact]
    public async Task SearchAsync_NameWithSeparatorInLegacyFolder_ReadsExistingIndex()
    {
        var rootPath = CreateRootPath();

        try
        {
            var luceneRoot = Path.Combine(rootPath, "Sites", "Default", "Lucene");
            var legacyPath = Path.Combine(luceneRoot, "blog", "en");
            CreateIndexWithOneDocument(legacyPath);

            using var store = CreateStore(rootPath);

            var index = new IndexProfile
            {
                Id = "profile",
                IndexFullName = "blog/en",
            };

            Assert.True(await store.ExistsAsync(index.IndexFullName));

            var numDocs = -1;

            await store.SearchAsync(index, searcher =>
            {
                numDocs = searcher.IndexReader.NumDocs;
                return Task.CompletedTask;
            });

            Assert.Equal(1, numDocs);

            await store.WriteAndClose(index);

            Assert.False(Directory.Exists(Path.Combine(luceneRoot, "blog_47en")));

            await store.RemoveAsync(index);

            Assert.False(Directory.Exists(legacyPath));
            Assert.True(Directory.Exists(luceneRoot));
        }
        finally
        {
            DeleteRootPath(rootPath);
        }
    }

    [Fact]
    public async Task WriteAsync_NameWithSeparatorWithoutLegacyFolder_CreatesEncodedFolder()
    {
        var rootPath = CreateRootPath();

        try
        {
            using var store = CreateStore(rootPath);

            var index = new IndexProfile
            {
                Id = "profile",
                IndexFullName = "blog/en",
            };

            await store.WriteAndClose(index);

            var luceneRoot = Path.Combine(rootPath, "Sites", "Default", "Lucene");
            Assert.True(Directory.Exists(Path.Combine(luceneRoot, "blog_47en")));
            Assert.False(Directory.Exists(Path.Combine(luceneRoot, "blog")));
            Assert.True(await store.ExistsAsync(index.IndexFullName));
        }
        finally
        {
            DeleteRootPath(rootPath);
        }
    }

    [Theory]
    [InlineData("a/..")]
    [InlineData("a/.")]
    [InlineData("a/../../x")]
    [InlineData("Lucene/../x")]
    public async Task ExistsAsync_NameWithSeparatorAndDotSegment_DoesNotUseLegacyFolder(string indexFullName)
    {
        var rootPath = CreateRootPath();

        try
        {
            using var store = CreateStore(rootPath);

            // These names resolve to the root folder, or to folders next to it, which exist but aren't index folders.
            Directory.CreateDirectory(Path.Combine(rootPath, "Sites", "Default", "Lucene", "a"));
            Directory.CreateDirectory(Path.Combine(rootPath, "Sites", "Default", "x"));

            Assert.False(await store.ExistsAsync(indexFullName));
        }
        finally
        {
            DeleteRootPath(rootPath);
        }
    }

    private static void CreateIndexWithOneDocument(string path)
    {
        using var directory = FSDirectory.Open(path);
        using var analyzer = new StandardAnalyzer(LuceneConstants.DefaultVersion);
        using var writer = new IndexWriter(directory, new IndexWriterConfig(LuceneConstants.DefaultVersion, analyzer));

        writer.AddDocument([new StringField("id", "1", Field.Store.YES)]);
        writer.Commit();
    }

    private static string CreateRootPath()
    {
        return Path.Combine(Path.GetTempPath(), "oc-lucene-index-store-tests", Guid.NewGuid().ToString("N"));
    }

    private static void DeleteRootPath(string rootPath)
    {
        if (Directory.Exists(rootPath))
        {
            Directory.Delete(rootPath, recursive: true);
        }
    }

    private static LuceneIndexStore CreateStore(string rootPath)
    {
        var clock = new Mock<IClock>();
        clock.SetupGet(clock => clock.UtcNow).Returns(DateTime.UtcNow);

        var luceneOptions = new LuceneOptions();
        luceneOptions.Analyzers.Add(new LuceneAnalyzer(
            LuceneConstants.DefaultAnalyzer,
            new StandardAnalyzer(LuceneConstants.DefaultVersion)));

        return new LuceneIndexStore(
            clock.Object,
            new ShellSettings { Name = "Default" },
            Options.Create(new ShellOptions
            {
                ShellsApplicationDataPath = rootPath,
                ShellsContainerName = "Sites",
            }),
            new LuceneAnalyzerManager(Options.Create(luceneOptions)),
            NullLogger<LuceneIndexStore>.Instance);
    }
}
