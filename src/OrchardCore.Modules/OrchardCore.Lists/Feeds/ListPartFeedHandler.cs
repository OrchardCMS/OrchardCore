using OrchardCore.ContentManagement.Handlers;
using OrchardCore.Feeds.Models;
using OrchardCore.Lists.Models;

namespace OrchardCore.Lists.Drivers;

public class ListPartFeedHandler : ContentPartHandler<ListPart>
{
    public override Task GetContentItemAspectAsync(ContentItemAspectContext context, ListPart part)
    {
        return context.ForAsync<FeedMetadata>(feedMetadata =>
        {
            // Keep the current values, which enable the feed by default, if they are not defined. This is handy to migrate
            // the old feeds, and for the named list parts, which don't have feed options.
            feedMetadata.DisableRssFeed = part.Content.DisableRssFeed ?? feedMetadata.DisableRssFeed;
            feedMetadata.FeedProxyUrl = part.Content.FeedProxyUrl ?? feedMetadata.FeedProxyUrl;

            return Task.CompletedTask;
        });
    }
}
