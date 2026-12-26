using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.ContentManagement.Display.Models;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Lists.Models;

namespace OrchardCore.Lists.Feeds;

public sealed class ListPartFeedDisplayDriver : ContentPartDisplayDriver<ListPart>
{
    public override IDisplayResult Display(ListPart listPart, BuildPartDisplayContext context)
    {
        return Dynamic("ListPartFeed", static (shape, state) =>
        {
            shape.ContentItem = state.ContentItem;
            shape.PartName = state.TypePartDefinition.GetFeedPartName();
            shape.FeedTitle = state.TypePartDefinition.GetFeedTitle(state.ContentItem);
        }, (listPart.ContentItem, context.TypePartDefinition))
        .Location(OrchardCoreConstants.DisplayType.Detail, "Content");
    }

    public override IDisplayResult Edit(ListPart part, BuildPartEditorContext context)
    {
        return Initialize<ListFeedEditViewModel>("ListPartFeed_Edit", m =>
        {
            m.DisableRssFeed = part.Content.DisableRssFeed ?? false;
            m.FeedProxyUrl = part.Content.FeedProxyUrl;
            m.FeedItemsCount = part.Content.FeedItemsCount ?? ListFeedQuery.DefaultItemsCount;
            m.ContentItem = part.ContentItem;
            m.PartName = context.TypePartDefinition.GetFeedPartName();
        });
    }

    public override async Task<IDisplayResult> UpdateAsync(ListPart part, UpdatePartEditorContext context)
    {
        var model = new ListFeedEditViewModel
        {
            ContentItem = part.ContentItem,
        };

        await context.Updater.TryUpdateModelAsync(model, Prefix, t => t.DisableRssFeed, t => t.FeedProxyUrl, t => t.FeedItemsCount);

        part.Content.DisableRssFeed = model.DisableRssFeed;
        part.Content.FeedProxyUrl = model.FeedProxyUrl;
        part.Content.FeedItemsCount = model.FeedItemsCount;

        return Edit(part, context);
    }
}
