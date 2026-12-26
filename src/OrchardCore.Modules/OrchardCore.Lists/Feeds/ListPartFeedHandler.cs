using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Handlers;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.Feeds.Models;
using OrchardCore.Lists.Helpers;
using OrchardCore.Lists.Models;

namespace OrchardCore.Lists.Drivers;

public class ListPartFeedHandler : ContentPartHandler<ListPart>
{
    private readonly IContentDefinitionManager _contentDefinitionManager;

    public ListPartFeedHandler(IContentDefinitionManager contentDefinitionManager)
    {
        _contentDefinitionManager = contentDefinitionManager;
    }

    public override Task GetContentItemAspectAsync(ContentItemAspectContext context, ListPart part)
    {
        return context.ForAsync<FeedMetadata>(async feedMetadata =>
        {
            // This handler is called for each list part, but the aspect describes the feed of the one that isn't a named part.
            var definition = await _contentDefinitionManager.GetTypeDefinitionAsync(context.ContentItem.ContentType);

            if (!context.ContentItem.TryGet<ListPart>(definition.GetListPart().Name, out var listPart))
            {
                return;
            }

            // Enable the feed by default if the property is not defined. This is handy to migrate the old feeds.
            feedMetadata.DisableRssFeed = listPart.Content.DisableRssFeed ?? false;
            feedMetadata.FeedProxyUrl = listPart.Content.FeedProxyUrl;
        });
    }
}
