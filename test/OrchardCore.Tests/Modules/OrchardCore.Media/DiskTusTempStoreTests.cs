using System.Buffers;
using System.IO.Pipelines;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OrchardCore.Environment.Shell;
using OrchardCore.FileStorage;
using OrchardCore.Media.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.Media;

public sealed class DiskTusTempStoreTests : IDisposable
{
    private readonly string _tempPath = Path.Combine(
        Path.GetTempPath(),
        nameof(DiskTusTempStoreTests),
        Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task AppendDataAsync_CanceledPipeReader_PersistsPartialData()
    {
        var shellSettings = new ShellSettings { Name = "tenant", VersionId = "tenant" };
        var tempDirectoryProvider = new DefaultTempDirectoryProvider(
            Options.Create(new TempDirectoryOptions { Path = _tempPath }),
            shellSettings);
        var store = new DiskTusTempStore(
            tempDirectoryProvider,
            NullLogger<DiskTusTempStore>.Instance);
        var data = "partial upload"u8.ToArray();
        var reader = new ClientDisconnectAwarePipeReader(new CanceledPipeReader(data));
        var cancellationToken = TestContext.Current.CancellationToken;

        await store.CreateFileAsync("file", cancellationToken);
        var bytesWritten = await store.AppendDataAsync("file", reader, 0, cancellationToken);

        Assert.Equal(data.Length, bytesWritten);

        using var stream = store.OpenReadStream("file");
        using var memoryStream = new MemoryStream();
        await stream.CopyToAsync(memoryStream, cancellationToken);
        Assert.Equal(data, memoryStream.ToArray());
    }

    [Theory]
    [InlineData("../outside.bin")]
    [InlineData("../../outside.bin")]
    [InlineData("sub/../../outside.bin")]
    [InlineData("..")]
    [InlineData(".")]
    public async Task CreateFileAsync_FileIdOutsideTempDirectory_Throws(string fileId)
    {
        var store = CreateStore();
        var cancellationToken = TestContext.Current.CancellationToken;

        await Assert.ThrowsAsync<ArgumentException>(() => store.CreateFileAsync(fileId, cancellationToken));
        await Assert.ThrowsAsync<ArgumentException>(() => store.FileExistAsync(fileId, cancellationToken));
        await Assert.ThrowsAsync<ArgumentException>(() => store.DeleteFileAsync(fileId, cancellationToken));
        Assert.Throws<ArgumentException>(() => store.OpenReadStream(fileId));
        Assert.Throws<ArgumentException>(() => store.GetFileLength(fileId));
    }

    [Fact]
    public async Task CreateFileAsync_RootedFileId_Throws()
    {
        var store = CreateStore();
        var fileId = Path.Combine(_tempPath, "outside.bin");

        await Assert.ThrowsAsync<ArgumentException>(() => store.CreateFileAsync(fileId, TestContext.Current.CancellationToken));
        Assert.False(File.Exists(fileId));
    }

    [Fact]
    public async Task CreateFileAsync_BackslashTraversalFileId_DoesNotCreateFileOutsideTempDirectory()
    {
        var store = CreateStore();
        var cancellationToken = TestContext.Current.CancellationToken;

        // '%5C' in the request URL decodes to a backslash, which is a directory separator on Windows.
        var fileId = "..\\..\\outside.bin";

        if (OperatingSystem.IsWindows())
        {
            await Assert.ThrowsAsync<ArgumentException>(() => store.CreateFileAsync(fileId, cancellationToken));
        }
        else
        {
            await store.CreateFileAsync(fileId, cancellationToken);
        }

        Assert.False(File.Exists(Path.Combine(_tempPath, "outside.bin")));
        Assert.False(File.Exists(Path.Combine(_tempPath, "tenant", "outside.bin")));
    }

    [Fact]
    public async Task CreateFileAsync_GeneratedFileId_CreatesFile()
    {
        var store = CreateStore();
        var cancellationToken = TestContext.Current.CancellationToken;
        var fileId = Guid.NewGuid().ToString("N");

        await store.CreateFileAsync(fileId, cancellationToken);

        Assert.True(await store.FileExistAsync(fileId, cancellationToken));
        Assert.Equal(0, store.GetFileLength(fileId));
    }

    private DiskTusTempStore CreateStore()
    {
        var shellSettings = new ShellSettings { Name = "tenant", VersionId = "tenant" };
        var tempDirectoryProvider = new DefaultTempDirectoryProvider(
            Options.Create(new TempDirectoryOptions { Path = _tempPath }),
            shellSettings);

        return new DiskTusTempStore(tempDirectoryProvider, NullLogger<DiskTusTempStore>.Instance);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempPath))
        {
            Directory.Delete(_tempPath, recursive: true);
        }
    }

    private sealed class CanceledPipeReader : PipeReader
    {
        private readonly byte[] _data;
        private bool _read;

        public CanceledPipeReader(byte[] data)
        {
            _data = data;
        }

        public override void AdvanceTo(SequencePosition consumed)
        {
        }

        public override void AdvanceTo(SequencePosition consumed, SequencePosition examined)
        {
        }

        public override void CancelPendingRead()
        {
        }

        public override void Complete(Exception exception = null)
        {
        }

        public override ValueTask<ReadResult> ReadAsync(CancellationToken cancellationToken = default)
        {
            Assert.False(_read);
            _read = true;

            return ValueTask.FromResult(
                new ReadResult(new ReadOnlySequence<byte>(_data), isCanceled: true, isCompleted: false));
        }

        public override bool TryRead(out ReadResult result)
        {
            result = default;
            return false;
        }
    }
}
