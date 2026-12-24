using Microsoft.Extensions.DependencyInjection;
using OrchardCore.BackgroundTasks;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Jobs;
using OrchardCore.Jobs.Models;
using OrchardCore.Localization;
using OrchardCore.Modules;
using OrchardCore.PublishLater.Indexes;
using YesSql;
using YesSql.Services;

namespace OrchardCore.PublishLater.Services;

/// <summary>
/// Finds the content items whose scheduled publish date arrived, and queues a run of <see cref="PublishLaterJob"/>
/// for each of them. Every server looks for them, which only reads the database; the runs are what publishes, and
/// a run is executed by a single server.
/// </summary>
[BackgroundTask(
    Schedule = "* * * * *",
    Description = "Queues the publication of the content items whose scheduled publish date time arrived.")]
public sealed class ScheduledPublishingBackgroundTask : IBackgroundTask
{
    public static LocalizationSource Title { get; } = LocalizationSource.Create<ScheduledPublishingBackgroundTask>("Scheduled Content Items Publisher");

    // After a publication failed, the content item is tried again after this delay, not every minute.
    private static readonly TimeSpan _retryAfter = TimeSpan.FromHours(1);

    private readonly IClock _clock;

    public ScheduledPublishingBackgroundTask(IClock clock)
    {
        _clock = clock;
    }

    public async Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;

        var session = serviceProvider.GetRequiredService<ISession>();

        var itemsToPublish = await session
            .QueryIndex<PublishLaterPartIndex>(index => index.Latest && !index.Published && index.ScheduledPublishDateTimeUtc < now)
            .ListAsync(cancellationToken);

        if (itemsToPublish.Count == 0)
        {
            return;
        }

        var jobManager = serviceProvider.GetRequiredService<IJobManager>();
        var toQueue = new List<string>();

        foreach (var item in itemsToPublish)
        {
            var last = await jobManager.FindLastAsync(PublishLaterJob.Name, item.ContentItemId);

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
            await jobManager.EnqueueAsync<PublishLaterJob>(new PublishLaterJobParameters { ContentItemId = contentItemId }, request =>
            {
                request.Title = titles.TryGetValue(contentItemId, out var title) && !string.IsNullOrEmpty(title) ? title : contentItemId;
                request.Trigger = JobTriggers.Schedule;
                request.DeduplicationKey = contentItemId;
                request.ConcurrencyKey = $"{PublishLaterJob.Name}:{contentItemId}";
                request.CorrelationId = contentItemId;
            });
        }
    }
}
