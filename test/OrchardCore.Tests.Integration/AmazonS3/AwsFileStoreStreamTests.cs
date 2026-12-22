using System.Net;
using Amazon;
using Amazon.S3;
using Amazon.S3.Model;
using Moq;
using OrchardCore.FileStorage;
using OrchardCore.FileStorage.AmazonS3;
using OrchardCore.Modules;
using Xunit;

namespace OrchardCore.Tests.Integration.AmazonS3;

public sealed class AwsFileStoreStreamTests
{
    [Theory]
    [InlineData(HttpStatusCode.NotFound, "Cannot get file stream because the file 'file.txt' does not exist.")]
    [InlineData(HttpStatusCode.Forbidden, "Error getting file stream for 'file.txt': Access denied")]
    public async Task GetFileStream_AsynchronousS3Failure_ThrowsFileStoreException(HttpStatusCode statusCode, string expectedMessage)
    {
        var response = new TaskCompletionSource<GetObjectResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var client = CreateClient(response.Task);
        var store = CreateStore(client.Object);
        var s3Exception = new AmazonS3Exception("Access denied") { StatusCode = statusCode };

        var streamTask = store.GetFileStreamAsync("file.txt");
        Assert.False(streamTask.IsCompleted);
        response.SetException(s3Exception);

        var exception = await Assert.ThrowsAsync<FileStoreException>(() => streamTask);
        Assert.Equal(expectedMessage, exception.Message);
        if (statusCode != HttpStatusCode.NotFound)
        {
            Assert.Same(s3Exception, exception.InnerException);
        }
    }

    [Fact]
    public async Task GetFileStream_Success_ReturnsResponseStream()
    {
        using var stream = new MemoryStream("content"u8.ToArray());
        var client = CreateClient(Task.FromResult(new GetObjectResponse { ResponseStream = stream }));
        var store = CreateStore(client.Object);

        var result = await store.GetFileStreamAsync("file.txt");

        Assert.Same(stream, result);
    }

    private static Mock<IAmazonS3> CreateClient(Task<GetObjectResponse> response)
    {
        var client = new Mock<IAmazonS3>();
        client.SetupGet(client => client.Config).Returns(new AmazonS3Config { RegionEndpoint = RegionEndpoint.USEast1 });
        client.Setup(client => client.GetObjectAsync(
            It.Is<GetObjectRequest>(request => request.BucketName == "test-bucket" && request.Key == "media/file.txt"),
            It.IsAny<CancellationToken>())).Returns(response);
        return client;
    }

    private static AwsFileStore CreateStore(IAmazonS3 client)
        => new(Mock.Of<IClock>(), new AwsStorageOptions { BucketName = "test-bucket", BasePath = "media" }, client);
}
