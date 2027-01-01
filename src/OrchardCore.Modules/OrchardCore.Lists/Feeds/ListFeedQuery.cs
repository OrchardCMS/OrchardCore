using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Models;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Feeds;
using OrchardCore.Feeds.Models;
using OrchardCore.Lists.Helpers;
using OrchardCore.Lists.Indexes;
using OrchardCore.Lists.Models;
using YesSql;

namespace OrchardCore.Lists.Feeds;

public class ListFeedQuery : IFeedQueryProvider, IFeedQuery
{
    public const int DefaultItemsCount = 20;

    private readonly IContentManager _contentManager;
    private readonly IContentDefinitionManager _contentDefinitionManager;
    private readonly ISession _session;

    public ListFeedQuery(
        IContentManager contentManager,
        IContentDefinitionManager contentDefinitionManager,
        ISession session)
    {
        _contentManager = contentManager;
        _contentDefinitionManager = contentDefinitionManager;
        _session = session;
    }

    public async Task<FeedQueryMatch> MatchAsync(FeedContext context)
    {
        var (contentItem, listPart) = await GetListAsync(context);

        if (listPart == null)
        {
            return null;
        }

        var feedMetadata = await _contentManager.GetFeedMetadataAsync(contentItem, listPart.GetFeedPartName());

        if (feedMetadata.DisableRssFeed)
        {
            return null;
        }

        return new FeedQueryMatch { FeedQuery = this, Priority = -5 };
    }

    public async Task ExecuteAsync(FeedContext context)
    {
        var (contentItem, listPart) = await GetListAsync(context);

        if (listPart == null)
        {
            return;
        }

        var title = listPart.GetFeedTitle(contentItem);
        var contentItemMetadata = await _contentManager.PopulateAspectAsync<ContentItemMetadata>(contentItem);
        var bodyAspect = await _contentManager.PopulateAspectAsync<BodyAspect>(contentItem);
        var routes = contentItemMetadata.DisplayRouteValues;

        if (context.Format == "rss")
        {
            var link = new XElement("link");
            context.Response.Element.SetElementValue("title", title);
            context.Response.Element.Add(link);

            context.Response.Element.Add(new XElement("description", new XCData(bodyAspect.Body?.ToString() ?? string.Empty)));

            context.Response.Contextualize(contextualize =>
            {
                var request = contextualize.Url.ActionContext.HttpContext.Request;
                var url = contextualize.Url.Action(routes["action"].ToString(), routes["controller"].ToString(), routes, request.Scheme);

                link.Add(url);
            });
        }
        else
        {
            context.Builder.AddProperty(context, null, "title", title);
            context.Builder.AddProperty(context, null, new XElement("description", new XCData(bodyAspect.Body?.ToString() ?? string.Empty)));

            context.Response.Contextualize(contextualize =>
            {
                var request = contextualize.Url.ActionContext.HttpContext.Request;
                var url = contextualize.Url.Action(routes["action"].ToString(), routes["controller"].ToString(), routes, request.Scheme);

                context.Builder.AddProperty(context, null, "link", url);
            });
        }

        int itemsCount = contentItem.TryGet<ListPart>(listPart.Name, out var part)
            ? part.Content.FeedItemsCount ?? DefaultItemsCount
            : DefaultItemsCount;

        IEnumerable<ContentItem> items;

        items = itemsCount == 0
            ? Enumerable.Empty<ContentItem>()
            : await _session.Query<ContentItem>()
                .With<ContainedPartIndex>(x => x.ListContentItemId == contentItem.ContentItemId)
                .WithListPart(listPart.GetFilterName())
                .With<ContentItemIndex>(x => x.Published)
                .OrderByDescending(x => x.CreatedUtc)
                .Take(itemsCount)
                .ListAsync();

        foreach (var item in items)
        {
            context.Builder.AddItem(context, item);
        }
    }

    /// <summary>
    /// Gets the container and the list part of the feed: the one with the requested name, or without a name the only one of the
    /// content type, or else the one that isn't a named part.
    /// </summary>
    private async Task<(ContentItem ContentItem, ContentTypePartDefinition ListPart)> GetListAsync(FeedContext context)
    {
        var model = new ListFeedQueryViewModel();

        if (!await context.Updater.TryUpdateModelAsync(model) || model.ContentItemId == null)
        {
            return default;
        }

        var contentItem = await _contentManager.GetAsync(model.ContentItemId);

        if (contentItem == null)
        {
            return default;
        }

        var definition = await _contentDefinitionManager.GetTypeDefinitionAsync(contentItem.ContentType);
        var listParts = definition?.GetListParts() ?? [];

        if (string.IsNullOrEmpty(model.PartName) && listParts.Length == 1)
        {
            return (contentItem, listParts[0]);
        }

        var partName = string.IsNullOrEmpty(model.PartName) ? nameof(ListPart) : model.PartName;

        return (contentItem, listParts.FirstOrDefault(part => part.Name == partName));
    }
}
