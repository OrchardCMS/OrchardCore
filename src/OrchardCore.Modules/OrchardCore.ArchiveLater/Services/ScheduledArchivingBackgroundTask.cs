using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrchardCore.ArchiveLater.Indexes;
using OrchardCore.ArchiveLater.Models;
using OrchardCore.BackgroundTasks;
using OrchardCore.ContentManagement;
using OrchardCore.Entities;
using OrchardCore.Localization;
using OrchardCore.Modules;
using YesSql;

namespace OrchardCore.ArchiveLater.Services;

[BackgroundTask(
    Schedule = "* * * * *",
    Description = "Archives content items when their scheduled archive date time arrives.")]
public sealed class ScheduledArchivingBackgroundTask : IBackgroundTask
{
    public static LocalizationSource Title { get; } = LocalizationSource.Create<ScheduledArchivingBackgroundTask>("Content Items Archiver");

    private readonly ILogger _logger;
    private readonly IClock _clock;

    public ScheduledArchivingBackgroundTask(ILogger<ScheduledArchivingBackgroundTask> logger, IClock clock)
    {
        _logger = logger;
        _clock = clock;
    }

    public async Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        var itemsToArchive = await serviceProvider
            .GetRequiredService<ISession>()
            .QueryIndex<ArchiveLaterPartIndex>(index => index.Latest && index.Published && index.ScheduledArchiveDateTimeUtc < _clock.UtcNow)
            .ListAsync(cancellationToken);

        if (itemsToArchive.Count == 0)
        {
            return;
        }

        var contentManager = serviceProvider.GetRequiredService<IContentManager>();

        foreach (var item in itemsToArchive)
        {
            var contentItem = await contentManager.GetAsync(item.ContentItemId);

            if (contentItem.TryGet<ArchiveLaterPart>(out var part))
            {
                part.ScheduledArchiveUtc = null;
                part.Apply();
            }

            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Archiving scheduled content item {ContentItemId}.", contentItem.ContentItemId);
            }

            await contentManager.UnpublishAsync(contentItem);
        }
    }
}
