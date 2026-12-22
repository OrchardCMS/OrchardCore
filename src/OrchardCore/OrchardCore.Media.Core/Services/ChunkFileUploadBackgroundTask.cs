using OrchardCore.BackgroundTasks;
using OrchardCore.Localization;

namespace OrchardCore.Media.Services;

[BackgroundTask(Schedule = "0 0 * * *", Description = "Checks for abandoned file uploads.")]
public sealed class ChunkFileUploadBackgroundTask : IBackgroundTask
{
    public static LocalizationSource Title { get; } = LocalizationSource.Create<ChunkFileUploadBackgroundTask>("Abandoned File Uploads Cleaner");

    private readonly IChunkFileUploadService _chunkFileUploadService;

    public ChunkFileUploadBackgroundTask(IChunkFileUploadService chunkFileUploadService) =>
        _chunkFileUploadService = chunkFileUploadService;

    public Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        _chunkFileUploadService.PurgeTempDirectory();

        return Task.CompletedTask;
    }
}
