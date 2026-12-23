using OrchardCore.FileStorage;
using OrchardCore.Media;
using OrchardCore.Media.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.Media;

public class MediaFileStorePathHelperTests
{
    [Theory]
    [InlineData("_users/alice/file.svg", "_users/alice/file.svg")]
    [InlineData("/folder/sub folder/", "folder/sub folder")]
    [InlineData("folder\\file.svg", "folder/file.svg")]
    [InlineData("folder/100%25off.jpg", "folder/100%25off.jpg")]
    [InlineData("x/%2e%2e/_users/alice", "x/%2e%2e/_users/alice")]
    [InlineData("", "")]
    public async Task ResolveAuthorizedPathAsync_PathWithoutDotOrEmptySegment_NormalizesWithoutCallingFileStore(string path, string expected)
    {
        // Arrange
        var fileStore = new Mock<IMediaFileStore>(MockBehavior.Strict);

        // Act
        var resolved = await fileStore.Object.ResolveAuthorizedPathAsync(path);

        // Assert
        Assert.Equal(expected, resolved);
        fileStore.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("_users/alice/../bob/file.svg", "_users/bob/file.svg")]
    [InlineData("_users/alice/./file.svg", "_users/alice/file.svg")]
    [InlineData("_users//alice/file.svg", "_users/alice/file.svg")]
    public async Task ResolveAuthorizedPathAsync_PathWithDotOrEmptySegment_ResolvesThroughFileStore(string path, string expected)
    {
        // Arrange
        var fileStore = new Mock<IMediaFileStore>();
        fileStore
            .Setup(fs => fs.GetFileInfoAsync(It.IsAny<string>()))
            .ReturnsAsync((IFileStoreEntry)null);
        fileStore
            .Setup(fs => fs.GetDirectoryInfoAsync(It.IsAny<string>()))
            .ReturnsAsync((IFileStoreEntry)null);

        // Act
        var resolved = await fileStore.Object.ResolveAuthorizedPathAsync(path);

        // Assert
        Assert.Equal(expected, resolved);
        fileStore.Verify(fs => fs.GetFileInfoAsync(path), Times.Once);
    }

    [Fact]
    public async Task ResolveAuthorizedPathAsync_DeepMissingPath_CallsAreBoundedByExistingFolders()
    {
        // Arrange
        var fileStore = CreateFileStoreIgnoringTrailingDots("folder");
        var missingFolders = string.Join('/', Enumerable.Repeat("missing", 200));

        // Act
        var resolved = await fileStore.Object.ResolveAuthorizedPathAsync("folder./" + missingFolders);

        // Assert
        Assert.Equal("folder/" + missingFolders, resolved);

        // The whole path, 'folder.' and the first missing folder.
        fileStore.Verify(fs => fs.GetDirectoryInfoAsync(It.IsAny<string>()), Times.Exactly(3));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(20)]
    public async Task ResolveAuthorizedPathAsync_AliasOfExistingFolder_ResolvesAtAnyDepth(int missingFolderCount)
    {
        // Arrange
        // The path must be authorized as '_users/alice', however many missing folders are below it.
        var fileStore = CreateFileStoreIgnoringTrailingDots("_users", "_users/alice");
        var missingFolders = string.Join('/', Enumerable.Repeat("missing", missingFolderCount));

        // Act
        var resolved = await fileStore.Object.ResolveAuthorizedPathAsync("x/../_users./alice/" + missingFolders);

        // Assert
        Assert.Equal("_users/alice/" + missingFolders, resolved);
    }

    /// <summary>
    /// Creates a file store with the specified folders, which ignores the trailing dots of a folder name as Windows does.
    /// </summary>
    private static Mock<IMediaFileStore> CreateFileStoreIgnoringTrailingDots(params string[] folders)
    {
        var fileStore = new Mock<IMediaFileStore>();
        fileStore
            .Setup(fs => fs.GetFileInfoAsync(It.IsAny<string>()))
            .ReturnsAsync((IFileStoreEntry)null);
        fileStore
            .Setup(fs => fs.GetDirectoryInfoAsync(It.IsAny<string>()))
            .ReturnsAsync((string path) =>
            {
                var folder = string.Join('/', path.Split('/').Select(segment => segment.TrimEnd('.')));

                return folders.Contains(folder)
                    ? Mock.Of<IFileStoreEntry>(entry => entry.Path == folder && entry.IsDirectory)
                    : null;
            });

        return fileStore;
    }
}
