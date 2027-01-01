using Azure.Storage.Blobs;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OrchardCore.FileStorage;
using OrchardCore.FileStorage.AzureBlob;
using OrchardCore.Media.Core;
using OrchardCore.Modules;
using Xunit;

namespace OrchardCore.Tests.Integration.AzureBlob;

/// <summary>
/// Integration tests for <see cref="BlobFileStore"/> that run against Azurite.
/// Subclasses set <see cref="IsHnsEnabled"/> to exercise Gen1 (flat) or Gen2 (HNS) code paths.
/// </summary>
public abstract class BlobFileStoreTestsBase : IAsyncLifetime
{
    private const string ConnectionStringEnvVar = "AZURITE_CONNECTION_STRING";

    /// <summary>
    /// Override for <see cref="BlobStorageOptions.UseHierarchicalNamespace"/>.
    /// <c>null</c> (default) lets <see cref="BlobFileStore.EnsureCapabilitiesAsync"/> auto-detect
    /// via <c>GetAccountInfo</c>. Set to <c>false</c> to force flat-namespace (Gen1) behavior
    /// against an HNS-enabled Azurite instance.
    /// </summary>
    protected virtual bool? UseHierarchicalNamespaceOverride => null;

    protected virtual string BasePath => "";

    /// <summary>
    /// Creates the test container. Gen1 uses the Blob SDK (flat namespace).
    /// Gen2 subclasses override to use the DataLake SDK, which stamps the container as an HNS filesystem.
    /// </summary>
    protected virtual async Task CreateContainerAsync(string connectionString, string containerName)
        => await new BlobContainerClient(connectionString, containerName).CreateIfNotExistsAsync();

    private BlobFileStore _store;
    private BlobContainerClient _containerClient;
    private string _containerName;

    protected BlobContainerClient ContainerClient => _containerClient;

    protected BlobFileStore Store => _store;

    public async ValueTask InitializeAsync()
    {
        var connectionString = System.Environment.GetEnvironmentVariable(ConnectionStringEnvVar);
        _containerName = $"test-{Guid.NewGuid():N}";

        var options = new TestBlobStorageOptions
        {
            ConnectionString = connectionString,
            ContainerName = _containerName,
            BasePath = BasePath,
            UseHierarchicalNamespace = UseHierarchicalNamespaceOverride,
        };

        await CreateContainerAsync(connectionString, _containerName);
        _containerClient = new BlobContainerClient(connectionString, _containerName);

        var clock = Mock.Of<IClock>(c => c.UtcNow == DateTime.UtcNow);
        var contentTypeProvider = new FileExtensionContentTypeProvider();

        _store = new BlobFileStore(options, clock, contentTypeProvider);
    }

    public async ValueTask DisposeAsync()
    {
        if (_containerClient is not null)
        {
            await _containerClient.DeleteIfExistsAsync();
        }
    }

    protected async Task<string> CreateTestFileAsync(string path, string content = "test content")
    {
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content));
        return await _store.CreateFileFromStreamAsync(path, stream);
    }

    protected async Task<string> ReadFileContentAsync(string path)
    {
        using var stream = await _store.GetFileStreamAsync(path);
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync();
    }

    protected Task<bool> TryCreateDirectoryAsync(string path)
        => _store.TryCreateDirectoryAsync(path);

    protected Task<bool> TryDeleteDirectoryAsync(string path)
        => _store.TryDeleteDirectoryAsync(path);

    protected Task<IFileStoreEntry> GetDirectoryInfoAsync(string path)
        => _store.GetDirectoryInfoAsync(path);

    protected Task<IFileStoreEntry> GetFileInfoAsync(string path)
        => _store.GetFileInfoAsync(path);

    protected IAsyncEnumerable<IFileStoreEntry> GetDirectoryContentAsync(string path = null, bool includeSubDirectories = false)
        => _store.GetDirectoryContentAsync(path, includeSubDirectories);

    protected Task MoveFileAsync(string oldPath, string newPath)
        => _store.MoveFileAsync(oldPath, newPath);

    // -- File operations --

    [AzuriteFact]
    public async Task RelativeSegments_NeverReachAnotherContainer()
    {
        var connectionString = System.Environment.GetEnvironmentVariable(ConnectionStringEnvVar);
        var otherContainerName = $"other-{Guid.NewGuid():N}";
        var otherContainer = new BlobContainerClient(connectionString, otherContainerName);
        await otherContainer.CreateAsync();

        try
        {
            var otherBlob = otherContainer.GetBlobClient("secret.txt");
            await otherBlob.UploadAsync(BinaryData.FromString("secret"));

            var levels = BasePath.Split('/', StringSplitOptions.RemoveEmptyEntries).Length + 1;
            foreach (var parent in new[] { "../", @"..\" })
            {
                var path = string.Concat(Enumerable.Repeat(parent, levels)) + $"{otherContainerName}/secret.txt";

                Assert.Null(await GetFileInfoAsync(path));
                await Assert.ThrowsAsync<FileStoreException>(() => ReadFileContentAsync(path));
                await Assert.ThrowsAsync<FileStoreException>(() => Store.TryDeleteFileAsync(path));
                await Assert.ThrowsAsync<FileStoreException>(() => Store.CopyFileAsync(path, "copy.txt"));
            }

            Assert.True((await otherBlob.ExistsAsync()).Value);
        }
        finally
        {
            await otherContainer.DeleteAsync();
        }
    }

    [AzuriteFact]
    public async Task CreateFile_ReturnsPath()
    {
        var result = await CreateTestFileAsync("folder/file.txt");
        Assert.Equal("folder/file.txt", result);
    }

    [AzuriteFact]
    public async Task GetFileInfo_ReturnsCorrectMetadata()
    {
        var content = "hello world";
        await CreateTestFileAsync("info-test.txt", content);

        var info = await _store.GetFileInfoAsync("info-test.txt");

        Assert.NotNull(info);
        Assert.Equal("info-test.txt", info.Path);
        Assert.Equal("info-test.txt", info.Name);
        Assert.Equal(content.Length, info.Length);
        Assert.False(info.IsDirectory);
    }

    [AzuriteFact]
    public async Task GetFileInfo_NonExistent_ReturnsNull()
    {
        var info = await _store.GetFileInfoAsync("does-not-exist.txt");
        Assert.Null(info);
    }

    [AzuriteFact]
    public async Task GetFileStream_ReturnsContent()
    {
        var expected = "stream content test";
        await CreateTestFileAsync("stream-test.txt", expected);

        var actual = await ReadFileContentAsync("stream-test.txt");

        Assert.Equal(expected, actual);
    }

    [AzuriteFact]
    public async Task GetFileStream_NonExistent_Throws()
    {
        await Assert.ThrowsAsync<FileStoreException>(
            () => _store.GetFileStreamAsync("no-such-file.txt"));
    }

    [AzuriteFact]
    public async Task DeleteFile_ReturnsTrue()
    {
        await CreateTestFileAsync("delete-me.txt");

        var result = await _store.TryDeleteFileAsync("delete-me.txt");

        Assert.True(result);
        Assert.Null(await _store.GetFileInfoAsync("delete-me.txt"));
    }

    [AzuriteFact]
    public async Task DeleteFile_NonExistent_ReturnsFalse()
    {
        var result = await _store.TryDeleteFileAsync("ghost.txt");
        Assert.False(result);
    }

    [AzuriteFact]
    public async Task CopyFile_CreatesNewFile()
    {
        var content = "copy me";
        await CreateTestFileAsync("original.txt", content);

        await _store.CopyFileAsync("original.txt", "copied.txt");

        Assert.Equal(content, await ReadFileContentAsync("original.txt"));
        Assert.Equal(content, await ReadFileContentAsync("copied.txt"));
    }

    [AzuriteFact]
    public async Task CopyFile_SamePath_Throws()
    {
        await CreateTestFileAsync("same.txt");

        await Assert.ThrowsAsync<FileStoreException>(
            () => _store.CopyFileAsync("same.txt", "same.txt"));
    }

    [AzuriteFact]
    public async Task CreateFile_OverwriteTrue_Succeeds()
    {
        await CreateTestFileAsync("overwrite.txt", "v1");

        using var stream = new MemoryStream("v2"u8.ToArray());
        await _store.CreateFileFromStreamAsync("overwrite.txt", stream, overwrite: true);

        var content = await ReadFileContentAsync("overwrite.txt");
        Assert.Equal("v2", content);
    }

    [AzuriteFact]
    public async Task CreateFile_OverwriteFalse_Throws()
    {
        await CreateTestFileAsync("no-overwrite.txt");

        using var stream = new MemoryStream("v2"u8.ToArray());
        await Assert.ThrowsAsync<FileStoreException>(
            () => _store.CreateFileFromStreamAsync("no-overwrite.txt", stream, overwrite: false));
    }

    // -- Directory operations --

    [AzuriteFact]
    public async Task GetDirectoryInfo_Root_ReturnsEntry()
    {
        var info = await _store.GetDirectoryInfoAsync(string.Empty);

        Assert.NotNull(info);
        Assert.True(info.IsDirectory);
    }

    [AzuriteFact]
    public async Task GetDirectoryInfo_Existing_ReturnsEntry()
    {
        await _store.TryCreateDirectoryAsync("my-folder");

        var info = await _store.GetDirectoryInfoAsync("my-folder");

        Assert.NotNull(info);
        Assert.True(info.IsDirectory);
        Assert.Equal("my-folder", info.Path);
    }

    [AzuriteFact]
    public async Task GetDirectoryInfo_NonExistent_ReturnsNull()
    {
        var info = await _store.GetDirectoryInfoAsync("no-such-folder");

        // Gen1 flat namespace: a directory "exists" if any blobs match the prefix.
        // Since there are none, it returns null.
        // Gen2 HNS: DataLake directory doesn't exist, returns null.
        Assert.Null(info);
    }

    [AzuriteFact]
    public async Task CreateDirectory_NewDirectory_Succeeds()
    {
        var result = await _store.TryCreateDirectoryAsync("new-dir");

        Assert.True(result);

        var info = await _store.GetDirectoryInfoAsync("new-dir");
        Assert.NotNull(info);
    }

    [AzuriteFact]
    public async Task DeleteDirectory_WithContents_DeletesAll()
    {
        await _store.TryCreateDirectoryAsync("dir-to-delete");
        await CreateTestFileAsync("dir-to-delete/file1.txt");
        await CreateTestFileAsync("dir-to-delete/file2.txt");

        var result = await _store.TryDeleteDirectoryAsync("dir-to-delete");

        Assert.True(result);
        Assert.Null(await _store.GetFileInfoAsync("dir-to-delete/file1.txt"));
        Assert.Null(await _store.GetFileInfoAsync("dir-to-delete/file2.txt"));
    }

    [AzuriteFact]
    public async Task DeleteDirectory_NonExistent_ReturnsFalse()
    {
        var result = await _store.TryDeleteDirectoryAsync("phantom-dir");
        Assert.False(result);
    }

    [AzuriteFact]
    public async Task DeleteDirectory_Root_Throws()
    {
        await Assert.ThrowsAsync<FileStoreException>(
            () => _store.TryDeleteDirectoryAsync(string.Empty));
    }

    // -- Move --

    [AzuriteFact]
    public async Task MoveFile_MovesToNewPath()
    {
        var content = "move me";
        await CreateTestFileAsync("src.txt", content);

        await _store.MoveFileAsync("src.txt", "dst.txt");

        Assert.Null(await _store.GetFileInfoAsync("src.txt"));
        Assert.Equal(content, await ReadFileContentAsync("dst.txt"));
    }

    [AzuriteFact]
    public async Task MoveFile_AcrossDirectories()
    {
        await _store.TryCreateDirectoryAsync("dir-a");
        await _store.TryCreateDirectoryAsync("dir-b");
        await CreateTestFileAsync("dir-a/moved.txt", "data");

        await _store.MoveFileAsync("dir-a/moved.txt", "dir-b/moved.txt");

        Assert.Null(await _store.GetFileInfoAsync("dir-a/moved.txt"));
        Assert.Equal("data", await ReadFileContentAsync("dir-b/moved.txt"));
    }

    // -- Directory content listing --

    [AzuriteFact]
    public async Task GetDirectoryContent_ListsFilesAndDirs()
    {
        await CreateTestFileAsync("root-file.txt");
        await _store.TryCreateDirectoryAsync("sub-dir");
        await CreateTestFileAsync("sub-dir/nested.txt");

        var entries = new List<IFileStoreEntry>();
        await foreach (var entry in _store.GetDirectoryContentAsync())
        {
            entries.Add(entry);
        }

        Assert.Contains(entries, e => e.Name == "root-file.txt" && !e.IsDirectory);
        Assert.Contains(entries, e => e.Name == "sub-dir" && e.IsDirectory);
    }

    [AzuriteFact]
    public async Task GetDirectoryContent_ExcludesMarkerFiles()
    {
        await _store.TryCreateDirectoryAsync("marker-test");

        var entries = new List<IFileStoreEntry>();
        await foreach (var entry in _store.GetDirectoryContentAsync("marker-test"))
        {
            entries.Add(entry);
        }

        // The marker file (OrchardCore.Media.txt) used in Gen1 should never appear in listings.
        Assert.DoesNotContain(entries, e => e.Name == "OrchardCore.Media.txt");
    }

    [AzuriteFact]
    public async Task GetDirectoryContent_Flat_ListsNestedContent()
    {
        await CreateTestFileAsync("flat/a.txt");
        await CreateTestFileAsync("flat/sub/b.txt");

        var entries = new List<IFileStoreEntry>();
        await foreach (var entry in _store.GetDirectoryContentAsync("flat", includeSubDirectories: true))
        {
            entries.Add(entry);
        }

        Assert.Contains(entries, e => !e.IsDirectory && e.Name == "a.txt");
        Assert.Contains(entries, e => !e.IsDirectory && e.Name == "b.txt");
    }

    [AzuriteFact]
    public async Task GetDirectoryContent_PreservesPlusSignInFileName()
    {
        // Regression test for #17764: BlobFileStore used to run blob names through
        // WebUtility.UrlDecode(), which turns a literal "+" into a space, corrupting the
        // reported entry name for files such as "My+File.jpg".
        await CreateTestFileAsync("plus-test/My+File.jpg");

        var entries = new List<IFileStoreEntry>();
        await foreach (var entry in _store.GetDirectoryContentAsync("plus-test"))
        {
            entries.Add(entry);
        }

        Assert.Contains(entries, e => !e.IsDirectory && e.Name == "My+File.jpg");
        Assert.DoesNotContain(entries, e => !e.IsDirectory && e.Name == "My File.jpg");
    }

    [AzuriteFact]
    public async Task GetDirectoryContent_Flat_PreservesPlusSignInFileName()
    {
        await CreateTestFileAsync("plus-flat/My+File.jpg");

        var entries = new List<IFileStoreEntry>();
        await foreach (var entry in _store.GetDirectoryContentAsync("plus-flat", includeSubDirectories: true))
        {
            entries.Add(entry);
        }

        Assert.Contains(entries, e => !e.IsDirectory && e.Name == "My+File.jpg");
        Assert.DoesNotContain(entries, e => !e.IsDirectory && e.Name == "My File.jpg");
    }

    [AzuriteFact]
    public async Task CreateDirectory_AlreadyExists_ReturnsFalse()
    {
        await _store.TryCreateDirectoryAsync("existing-dir");

        // Creating the same directory again should indicate it already existed.
        var result = await _store.TryCreateDirectoryAsync("existing-dir");

        // Gen1 (flat namespace) always returns true — no real directory object to check against.
        // Gen2 (HNS) returns false because the directory already exists as a first-class object.
        if (UseHierarchicalNamespaceOverride == false)
        {
            Assert.True(result);
        }
        else
        {
            Assert.False(result);
        }
    }

    [AzuriteFact]
    public async Task MoveFile_NonExistent_Throws()
    {
        await Assert.ThrowsAsync<FileStoreException>(
            () => _store.MoveFileAsync("no-such-file.txt", "destination.txt"));
    }

    [AzuriteFact]
    public async Task DeleteDirectory_WithNestedSubdirectories_DeletesAll()
    {
        await _store.TryCreateDirectoryAsync("parent");
        await _store.TryCreateDirectoryAsync("parent/child");
        await CreateTestFileAsync("parent/top.txt");
        await CreateTestFileAsync("parent/child/deep.txt");

        var result = await _store.TryDeleteDirectoryAsync("parent");

        Assert.True(result);
        Assert.Null(await _store.GetFileInfoAsync("parent/top.txt"));
        Assert.Null(await _store.GetFileInfoAsync("parent/child/deep.txt"));
        Assert.Null(await _store.GetDirectoryInfoAsync("parent"));
    }

    [AzuriteFact]
    public async Task GetDirectoryContent_Subdirectory_ListsOnlyDirectChildren()
    {
        await _store.TryCreateDirectoryAsync("listing");
        await CreateTestFileAsync("listing/file-a.txt");
        await _store.TryCreateDirectoryAsync("listing/inner");
        await CreateTestFileAsync("listing/inner/file-b.txt");

        var entries = new List<IFileStoreEntry>();
        await foreach (var entry in _store.GetDirectoryContentAsync("listing"))
        {
            entries.Add(entry);
        }

        Assert.Contains(entries, e => e.Name == "file-a.txt" && !e.IsDirectory);
        Assert.Contains(entries, e => e.Name == "inner" && e.IsDirectory);
        // file-b.txt is nested inside "inner", should not appear at this level.
        Assert.DoesNotContain(entries, e => e.Name == "file-b.txt");
    }

    [AzuriteFact]
    public async Task MoveFile_PreservesContent()
    {
        var content = "preserve this content across move";
        await CreateTestFileAsync("move-preserve.txt", content);

        await _store.MoveFileAsync("move-preserve.txt", "moved-preserve.txt");

        var actual = await ReadFileContentAsync("moved-preserve.txt");
        Assert.Equal(content, actual);
    }

    // -- NTFS-incompatible names, see https://github.com/OrchardCMS/OrchardCore/issues/17644 --

    private const string NtfsInvalidFolder = "test:asdf";

    [AzuriteFact]
    public async Task CreateFile_FolderWithNtfsInvalidCharacters_RoundTrips()
    {
        // Blob storage allows names that are invalid on NTFS, such as ':'.
        var path = $"{NtfsInvalidFolder}/file.txt";
        await CreateTestFileAsync(path, "ntfs invalid");

        var info = await GetFileInfoAsync(path);
        Assert.NotNull(info);
        Assert.Equal(path, info.Path);
        Assert.Equal("ntfs invalid", await ReadFileContentAsync(path));

        var entries = new List<IFileStoreEntry>();
        await foreach (var entry in GetDirectoryContentAsync(NtfsInvalidFolder))
        {
            entries.Add(entry);
        }

        Assert.Contains(entries, e => e.Name == "file.txt" && !e.IsDirectory);
    }

    [AzuriteFact]
    public async Task SetCache_FolderWithNtfsInvalidCharacters_CachesServesAndDeletes()
    {
        // The remote-store to local media cache flow from issue #17644: the cache must be able
        // to mirror a remote folder name that the local file system (NTFS) rejects.
        var path = $"{NtfsInvalidFolder}/cached.txt";
        await CreateTestFileAsync(path, "cache me");
        var entry = await GetFileInfoAsync(path);
        Assert.NotNull(entry);

        var cacheRoot = Directory.CreateTempSubdirectory("ms-cache-tests").FullName;
        try
        {
            using var cache = new DefaultMediaFileStoreCacheFileProvider(
                NullLogger<DefaultMediaFileStoreCacheFileProvider>.Instance,
                "/media",
                cacheRoot);

            await using (var stream = await Store.GetFileStreamAsync(entry))
            {
                await cache.SetCacheAsync(stream, entry, CancellationToken.None);
            }

            Assert.True(await cache.IsCachedAsync(path));

            // The static file middleware serves cached media through IFileProvider.
            var fileInfo = ((IFileProvider)cache).GetFileInfo('/' + path);
            Assert.True(fileInfo.Exists);
            using (var reader = new StreamReader(fileInfo.CreateReadStream()))
            {
                Assert.Equal("cache me", await reader.ReadToEndAsync());
            }

            Assert.True(await cache.TryDeleteDirectoryAsync(NtfsInvalidFolder));
            Assert.False(await cache.IsCachedAsync(path));
        }
        finally
        {
            Directory.Delete(cacheRoot, true);
        }
    }
}

/// <summary>
/// Concrete <see cref="BlobStorageOptions"/> for testing (the base class is abstract).
/// </summary>
internal sealed class TestBlobStorageOptions : BlobStorageOptions;

/// <summary>
/// Skips the test when <c>AZURITE_CONNECTION_STRING</c> is not set.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
internal sealed class AzuriteFactAttribute : FactAttribute
{
    public AzuriteFactAttribute(
        [System.Runtime.CompilerServices.CallerFilePath] string sourceFilePath = null,
        [System.Runtime.CompilerServices.CallerLineNumber] int sourceLineNumber = -1)
        : base(sourceFilePath, sourceLineNumber)
    {
        if (string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("AZURITE_CONNECTION_STRING")))
        {
            Skip = "Azurite is not configured. Set AZURITE_CONNECTION_STRING to run this test.";
        }
    }
}
