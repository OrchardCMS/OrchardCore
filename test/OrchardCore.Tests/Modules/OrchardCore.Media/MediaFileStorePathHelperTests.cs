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
}
