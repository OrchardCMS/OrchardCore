using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrchardCore.BackgroundTasks;
using OrchardCore.ContentManagement;
using OrchardCore.Localization;
using OrchardCore.Modules;
using OrchardCore.PublishLater.Indexes;
using OrchardCore.PublishLater.Models;
using YesSql;

namespace OrchardCore.PublishLater.Services;

[BackgroundTask(
    Schedule = "* * * * *",
    Description = "Publishes content items when their scheduled publish date time arrives.")]
public sealed class ScheduledPublishingBackgroundTask : IBackgroundTask
{
    public static LocalizationSource Title { get; } = LocalizationSource.Create<ScheduledPublishingBackgroundTask>("Scheduled Content Items Publisher");

    private readonly ILogger _logger;
    private readonly IClock _clock;

    public ScheduledPublishingBackgroundTask(ILogger<ScheduledPublishingBackgroundTask> logger, IClock clock)
    {
        _logger = logger;
        _clock = clock;
    }

    public async Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        var itemsToPublish = await serviceProvider
            .GetRequiredService<ISession>()
            .QueryIndex<PublishLaterPartIndex>(index => index.Latest && !index.Published && index.ScheduledPublishDateTimeUtc < _clock.UtcNow)
            .ListAsync(cancellationToken);

        if (itemsToPublish.Count == 0)
        {
            return;
        }

        var contentManager = serviceProvider.GetRequiredService<IContentManager>();

        foreach (var item in itemsToPublish)
        {
            var contentItem = await contentManager.GetAsync(item.ContentItemId, VersionOptions.Latest);

            if (contentItem.TryGet<PublishLaterPart>(out var part))
            {
                part.ScheduledPublishUtc = null;
                part.Apply();
            }

            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Publishing scheduled content item {ContentItemId}.", contentItem.ContentItemId);
            }

            await contentManager.PublishAsync(contentItem);
        }
    }
}
