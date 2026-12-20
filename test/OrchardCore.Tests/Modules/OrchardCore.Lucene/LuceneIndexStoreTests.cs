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
    public async Task SearchAsync_AfterCreatingEmptyIndex_OpensEmptyReader()
    {
        var rootPath = CreateRootPath();

        try
        {
            using var store = CreateStore(rootPath);

            var index = new IndexProfile
            {
                Id = "profile",
                IndexFullName = "index",
            };

            await store.WriteAndClose(index);

            var searchCompleted = false;

            await store.SearchAsync(index, searcher =>
            {
                searchCompleted = true;
                Assert.Equal(0, searcher.IndexReader.NumDocs);
                return Task.CompletedTask;
            });

            Assert.True(searchCompleted);
        }
        finally
        {
            DeleteRootPath(rootPath);
        }
    }

    [Theory]
    [InlineData("..")]
    [InlineData(".")]
    [InlineData("...")]
    [InlineData(". .")]
    [InlineData(" ")]
    public async Task RemoveAsync_DotOrWhiteSpaceName_DoesNotDeleteTenantFolders(string indexFullName)
    {
        var rootPath = CreateRootPath();

        try
        {
            using var store = CreateStore(rootPath);

            var tenantPath = Path.Combine(rootPath, "Sites", "Default");
            var markerPath = Path.Combine(tenantPath, "marker.txt");
            var otherIndexPath = Path.Combine(tenantPath, "Lucene", "other");
            Directory.CreateDirectory(otherIndexPath);
            await File.WriteAllTextAsync(markerPath, "marker", TestContext.Current.CancellationToken);

            await store.RemoveAsync(new IndexProfile { Id = "profile", IndexFullName = indexFullName });

            Assert.True(File.Exists(markerPath));
            Assert.True(Directory.Exists(otherIndexPath));
        }
        finally
        {
            DeleteRootPath(rootPath);
        }
    }

    [Theory]
    [InlineData("../x")]
    [InlineData("..\\x")]
    [InlineData("Lucene/../x")]
    [InlineData("a/../../x")]
    public async Task RemoveAsync_RelativeTraversalName_DoesNotDeleteSiblingFolder(string indexFullName)
    {
        var rootPath = CreateRootPath();

        try
        {
            using var store = CreateStore(rootPath);

            var siblingPath = Path.Combine(rootPath, "Sites", "Default", "x");
            Directory.CreateDirectory(siblingPath);

            await store.RemoveAsync(new IndexProfile { Id = "profile", IndexFullName = indexFullName });

            Assert.True(Directory.Exists(siblingPath));
        }
        finally
        {
            DeleteRootPath(rootPath);
        }
    }

    [Fact]
    public async Task RemoveAsync_AbsoluteName_DoesNotDeleteOutsideFolder()
    {
        var rootPath = CreateRootPath();

        try
        {
            using var store = CreateStore(rootPath);

            var outsidePath = Path.Combine(rootPath, "outside");
            Directory.CreateDirectory(outsidePath);

            await store.RemoveAsync(new IndexProfile { Id = "profile", IndexFullName = outsidePath });

            Assert.True(Directory.Exists(outsidePath));
        }
        finally
        {
            DeleteRootPath(rootPath);
        }
    }

    [Theory]
    [InlineData("..")]
    [InlineData(".")]
    [InlineData(" ")]
    public async Task ExistsAsync_DotOrWhiteSpaceName_ReturnsFalse(string indexFullName)
    {
        var rootPath = CreateRootPath();

        try
        {
            using var store = CreateStore(rootPath);

            // The tenant and the Lucene root folders exist, but must not be reported as an index.
            Assert.False(await store.ExistsAsync(indexFullName));
        }
        finally
        {
            DeleteRootPath(rootPath);
        }
    }

    [Theory]
    [InlineData("../x")]
    [InlineData("..\\x")]
    [InlineData("Lucene/../x")]
    [InlineData("a/../../x")]
    public async Task ExistsAsync_RelativeTraversalName_DoesNotResolveSiblingFolder(string indexFullName)
    {
        var rootPath = CreateRootPath();

        try
        {
            using var store = CreateStore(rootPath);

            Directory.CreateDirectory(Path.Combine(rootPath, "Sites", "Default", "x"));

            Assert.False(await store.ExistsAsync(indexFullName));
        }
        finally
        {
            DeleteRootPath(rootPath);
        }
    }

    [Fact]
    public async Task ExistsAsync_AbsoluteName_DoesNotResolveOutsideFolder()
    {
        var rootPath = CreateRootPath();

        try
        {
            using var store = CreateStore(rootPath);

            var outsidePath = Path.Combine(rootPath, "outside");
            Directory.CreateDirectory(outsidePath);

            Assert.False(await store.ExistsAsync(outsidePath));
        }
        finally
        {
            DeleteRootPath(rootPath);
        }
    }

    [Theory]
    [InlineData("..")]
    [InlineData(".")]
    [InlineData(" ")]
    public async Task WriteAsync_DotOrWhiteSpaceName_Throws(string indexFullName)
    {
        var rootPath = CreateRootPath();

        try
        {
            using var store = CreateStore(rootPath);

            await Assert.ThrowsAsync<ArgumentException>(
                () => store.WriteAndClose(new IndexProfile { Id = "profile", IndexFullName = indexFullName }));

            Assert.Empty(Directory.GetFileSystemEntries(Path.Combine(rootPath, "Sites", "Default", "Lucene")));
        }
        finally
        {
            DeleteRootPath(rootPath);
        }
    }

    [Theory]
    [InlineData("../x")]
    [InlineData("..\\x")]
    public async Task WriteAsync_RelativeTraversalName_CreatesIndexInsideRoot(string indexFullName)
    {
        var rootPath = CreateRootPath();

        try
        {
            using var store = CreateStore(rootPath);

            await store.WriteAndClose(new IndexProfile { Id = "profile", IndexFullName = indexFullName });

            var luceneRoot = Path.Combine(rootPath, "Sites", "Default", "Lucene");
            Assert.False(Directory.Exists(Path.Combine(rootPath, "Sites", "Default", "x")));
            Assert.Single(Directory.GetDirectories(luceneRoot));
            Assert.True(await store.ExistsAsync(indexFullName));
        }
        finally
        {
            DeleteRootPath(rootPath);
        }
    }

    [Fact]
    public async Task WriteAsync_AbsoluteName_CreatesIndexInsideRoot()
    {
        var rootPath = CreateRootPath();

        try
        {
            using var store = CreateStore(rootPath);

            var outsidePath = Path.Combine(rootPath, "outside");

            await store.WriteAndClose(new IndexProfile { Id = "profile", IndexFullName = outsidePath });

            Assert.False(Directory.Exists(outsidePath));
            Assert.Single(Directory.GetDirectories(Path.Combine(rootPath, "Sites", "Default", "Lucene")));
        }
        finally
        {
            DeleteRootPath(rootPath);
        }
    }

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
    public async Task WriteAsync_NameWithSeparatorWithoutLegacyFolder_CreatesEncodedFolderInsideRoot()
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

    [Fact]
    public async Task ExistsAsync_NameWithSeparatorResolvingToRoot_DoesNotUseLegacyFolder()
    {
        var rootPath = CreateRootPath();

        try
        {
            using var store = CreateStore(rootPath);

            // "a/.." resolves to the root folder, which exists, but is not the folder of an index.
            Directory.CreateDirectory(Path.Combine(rootPath, "Sites", "Default", "Lucene", "a"));

            Assert.False(await store.ExistsAsync("a/.."));
            Assert.False(await store.ExistsAsync("a/."));
        }
        finally
        {
            DeleteRootPath(rootPath);
        }
    }

    [Theory]
    [InlineData("index", true)]
    [InlineData("my.index", true)]
    [InlineData(".index", true)]
    [InlineData("..", false)]
    [InlineData(".", false)]
    [InlineData(". .", false)]
    [InlineData(" ", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidIndexName_Name_ReturnsExpected(string indexFullName, bool expected)
    {
        Assert.Equal(expected, LuceneIndexStore.IsValidIndexName(indexFullName));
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
