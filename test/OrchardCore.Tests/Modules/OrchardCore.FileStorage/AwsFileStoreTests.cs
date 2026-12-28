using Amazon.Runtime;
using Amazon.S3;
using OrchardCore.FileStorage;
using OrchardCore.FileStorage.AmazonS3;
using OrchardCore.Modules;

namespace OrchardCore.Tests.Modules.OrchardCore.FileStorage;

public class AwsFileStoreTests
{
    public static TheoryData<string> PathsWithRelativeSegments =>
    [
        @"..\private/secret.txt",
        "../private/secret.txt",
        "/../private/secret.txt",
        " ../private/secret.txt",
        "folder/../../private/secret.txt",
        @"folder\..\..\private\secret.txt",
        "folder/..",
        "..",
        "./secret.txt",
        "folder/./secret.txt",
    ];

    [Theory]
    [MemberData(nameof(PathsWithRelativeSegments))]
    public async Task GetInfoAsync_PathWithRelativeSegments_ReturnsNullWithoutRequest(string path)
    {
        await using var recorder = await RequestRecorder.StartAsync();
        var store = CreateStore(recorder);

        Assert.Null(await store.GetFileInfoAsync(path));
        Assert.Null(await store.GetDirectoryInfoAsync(path));
        Assert.Empty(recorder.Targets);
    }

    [Theory]
    [MemberData(nameof(PathsWithRelativeSegments))]
    public async Task ReadOrWriteAsync_PathWithRelativeSegments_ThrowsWithoutRequest(string path)
    {
        await using var recorder = await RequestRecorder.StartAsync();
        var store = CreateStore(recorder);

        await Assert.ThrowsAsync<FileStoreException>(() => store.GetFileStreamAsync(path));
        await Assert.ThrowsAsync<FileStoreException>(() => store.CreateFileFromStreamAsync(path, new MemoryStream([1]), overwrite: true));
        await Assert.ThrowsAsync<FileStoreException>(() => store.TryDeleteFileAsync(path));
        await Assert.ThrowsAsync<FileStoreException>(() => store.TryCreateDirectoryAsync(path));
        await Assert.ThrowsAsync<FileStoreException>(() => store.TryDeleteDirectoryAsync(path));
        await Assert.ThrowsAsync<FileStoreException>(() => store.CopyFileAsync(path, "copy.txt"));
        await Assert.ThrowsAsync<FileStoreException>(async () => await store.GetDirectoryContentAsync(path).ToListAsync(TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<FileStoreException>(async () => await store.GetDirectoryContentAsync(path, includeSubDirectories: true).ToListAsync(TestContext.Current.CancellationToken));
        Assert.Empty(recorder.Targets);
    }

    [Theory]
    [InlineData("..hidden/file.txt")]
    [InlineData("folder../file..txt")]
    [InlineData("%2e%2e/private/secret.txt")]
    [InlineData("%2e%2e%5cprivate/secret.txt")]
    [InlineData(".../private/secret.txt")]
    public async Task GetFileInfoAsync_PathWithDotsInNames_StaysInStore(string path)
    {
        await using var recorder = await RequestRecorder.StartAsync();
        var store = CreateStore(recorder);

        Assert.Null(await store.GetFileInfoAsync(path));

        var target = Assert.Single(recorder.Targets);
        Assert.StartsWith("/media/tenant/", target, StringComparison.Ordinal);
    }

    private static AwsFileStore CreateStore(RequestRecorder recorder)
    {
        var client = new AmazonS3Client(
            new BasicAWSCredentials("key", "secret"),
            new AmazonS3Config
            {
                ServiceURL = recorder.Url,
                ForcePathStyle = true,
                MaxErrorRetry = 0,
            });

        return new AwsFileStore(
            Mock.Of<IClock>(),
            new AwsStorageOptions { BucketName = "media", BasePath = "tenant" },
            client);
    }
}
