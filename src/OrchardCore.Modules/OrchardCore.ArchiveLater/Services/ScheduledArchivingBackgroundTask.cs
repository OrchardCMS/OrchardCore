using Microsoft.Extensions.DependencyInjection;
using OrchardCore.ArchiveLater.Indexes;
using OrchardCore.BackgroundTasks;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Jobs;
using OrchardCore.Jobs.Models;
using OrchardCore.Localization;
using OrchardCore.Modules;
using YesSql;
using YesSql.Services;

namespace OrchardCore.ArchiveLater.Services;

/// <summary>
/// Finds the content items whose scheduled archive date arrived, and queues a run of <see cref="ArchiveLaterJob"/>
/// for each of them. Every server looks for them, which only reads the database; the runs are what archives, and a
/// run is executed by a single server.
/// </summary>
[BackgroundTask(
    Schedule = "* * * * *",
    Description = "Queues the archiving of the content items whose scheduled archive date time arrived.")]
public sealed class ScheduledArchivingBackgroundTask : IBackgroundTask
{
    public static LocalizationSource Title { get; } = LocalizationSource.Create<ScheduledArchivingBackgroundTask>("Content Items Archiver");

    // After an archiving failed, the content item is tried again after this delay, not every minute.
    private static readonly TimeSpan _retryAfter = TimeSpan.FromHours(1);

    private readonly IClock _clock;

    public ScheduledArchivingBackgroundTask(IClock clock)
    {
        _clock = clock;
    }

    public async Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;

        var session = serviceProvider.GetRequiredService<ISession>();

        var itemsToArchive = await session
            .QueryIndex<ArchiveLaterPartIndex>(index => index.Latest && index.Published && index.ScheduledArchiveDateTimeUtc < now)
            .ListAsync(cancellationToken);

        if (itemsToArchive.Count == 0)
        {
            return;
        }

        var jobManager = serviceProvider.GetRequiredService<IJobManager>();
        var toQueue = new List<string>();

        foreach (var item in itemsToArchive)
        {
            var last = await jobManager.FindLastAsync(ArchiveLaterJob.Name, item.ContentItemId);

            if (last is not null && (!last.IsCompleted || (last.Status == JobRunStatus.Failed && last.CompletedUtc > now - _retryAfter)))
            {
                continue;
            }

            toQueue.Add(item.ContentItemId);
        }

        // The titles of the runs are read from the index of the content items, in batches, without loading them.
        var titles = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var batch in toQueue.Chunk(500))
        {
            foreach (var index in await session.QueryIndex<ContentItemIndex>(index => index.ContentItemId.IsIn(batch) && index.Latest).ListAsync(cancellationToken))
            {
                titles[index.ContentItemId] = index.DisplayText;
            }
        }

        foreach (var contentItemId in toQueue)
        {
            // The same deduplication key makes the servers that find the content item at the same time execute a single
            // run: they may each queue one, and the one queued last is removed when a server takes it. The same
            // concurrency key makes two runs for the same content item execute one after the other.
            await jobManager.EnqueueAsync<ArchiveLaterJob>(new ArchiveLaterJobParameters { ContentItemId = contentItemId }, request =>
            {
                request.Title = titles.TryGetValue(contentItemId, out var title) && !string.IsNullOrEmpty(title) ? title : contentItemId;
                request.Trigger = JobTriggers.Schedule;
                request.DeduplicationKey = contentItemId;
                request.ConcurrencyKey = $"{ArchiveLaterJob.Name}:{contentItemId}";
                request.CorrelationId = contentItemId;
            });
        }
    }
}
