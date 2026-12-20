using Microsoft.Extensions.Caching.Distributed;
using OrchardCore.Environment.Shell;
using OrchardCore.Locking.Distributed;
using OrchardCore.Media;
using OrchardCore.Media.Services;
using OrchardCore.Modules;

namespace OrchardCore.Tests.Modules.OrchardCore.Media;

public class DistributedMediaTusStoreTests
{
    [Theory]
    [InlineData("..\\..\\..\\outside")]
    [InlineData("../../outside")]
    [InlineData("file")]
    [InlineData("")]
    [InlineData("0f8fad5b-d9cb-469f-a165-70867728950e")]
    [InlineData("{0f8fad5bd9cb469fa16570867728950e}")]
    [InlineData("0f8fad5bd9cb469fa16570867728950e\\..")]
    public async Task FileExistAsync_InvalidFileId_ReturnsFalseWithoutReachingTempStore(string fileId)
    {
        var tempStore = new Mock<ITusTempStore>(MockBehavior.Strict);
        var store = CreateStore(tempStore.Object);
        var cancellationToken = TestContext.Current.CancellationToken;

        Assert.False(await store.FileExistAsync(fileId, cancellationToken));
        Assert.Null(await store.GetUploadLengthAsync(fileId, cancellationToken));
        Assert.Null(await store.GetUploadMetadataAsync(fileId, cancellationToken));
        Assert.Null(await store.GetExpirationAsync(fileId, cancellationToken));
        Assert.Equal(0L, await store.GetUploadOffsetAsync(fileId, cancellationToken));

        await store.DeleteFileAsync(fileId, cancellationToken);
        await store.SetExpirationAsync(fileId, DateTimeOffset.UtcNow, cancellationToken);

        await Assert.ThrowsAsync<FileNotFoundException>(() => store.AppendDataAsync(fileId, Stream.Null, cancellationToken));
        Assert.Throws<FileNotFoundException>(() => store.OpenReadStream(fileId));
        Assert.Throws<FileNotFoundException>(() => store.GetFileLength(fileId));

        // The strict mock throws on any call, so reaching this point means the temp store was never called.
        tempStore.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task FileExistAsync_GeneratedFileId_UsesTempStore()
    {
        var fileId = Guid.NewGuid().ToString("N");
        var cancellationToken = TestContext.Current.CancellationToken;

        var tempStore = new Mock<ITusTempStore>();
        tempStore.Setup(s => s.FileExistAsync(fileId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var store = CreateStore(tempStore.Object);

        Assert.True(await store.FileExistAsync(fileId, cancellationToken));
        tempStore.Verify(s => s.FileExistAsync(fileId, It.IsAny<CancellationToken>()), Times.Once);
    }

    private static DistributedMediaTusStore CreateStore(ITusTempStore tempStore)
    {
        IDistributedCache cache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));

        return new DistributedMediaTusStore(
            tempStore,
            cache,
            Mock.Of<IDistributedLock>(),
            new ShellSettings { Name = "tenant", VersionId = "tenant" },
            Mock.Of<IClock>(c => c.UtcNow == DateTime.UtcNow),
            Options.Create(new MediaOptions()),
            NullLogger<DistributedMediaTusStore>.Instance);
    }
}
