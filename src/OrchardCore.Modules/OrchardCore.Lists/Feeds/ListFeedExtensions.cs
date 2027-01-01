using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.Feeds.Models;
using OrchardCore.Lists.Helpers;
using OrchardCore.Lists.Models;

namespace OrchardCore.Lists.Feeds;

internal static class ListFeedExtensions
{
    /// <summary>
    /// Gets the 'partName' query string value of the feed of a list part. It's only needed by the named list parts of a content
    /// type with several ones, so that the address of the other feeds only contains the content item id.
    /// </summary>
    internal static string GetFeedPartName(this ContentTypePartDefinition listPart)
        => listPart.Name == nameof(ListPart) ? null : listPart.GetFilterName();

    internal static string GetFeedTitle(this ContentTypePartDefinition listPart, ContentItem contentItem)
        => listPart.GetFeedPartName() == null ? contentItem.DisplayText : $"{contentItem.DisplayText} - {listPart.DisplayName()}";

    /// <summary>
    /// Gets the options of a feed, from its 'partName' query string value.
    /// </summary>
    internal static async Task<FeedMetadata> GetFeedMetadataAsync(this IContentManager contentManager, ContentItem contentItem, string partName)
    {
        if (string.IsNullOrEmpty(partName))
        {
            return await contentManager.PopulateAspectAsync<FeedMetadata>(contentItem);
        }

        var feedMetadata = new FeedMetadata();

        if (contentItem.TryGet<ListPart>(partName, out var listPart))
        {
            feedMetadata.DisableRssFeed = listPart.Content.DisableRssFeed ?? false;
            feedMetadata.FeedProxyUrl = listPart.Content.FeedProxyUrl;
        }

        return feedMetadata;
    }
}
