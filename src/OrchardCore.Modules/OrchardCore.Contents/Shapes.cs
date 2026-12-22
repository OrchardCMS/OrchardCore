using Microsoft.Extensions.DependencyInjection;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display;
using OrchardCore.Contents.ViewModels;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.ModelBinding;

namespace OrchardCore.Contents;

public class Shapes : ShapeTableProvider
{
    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("Content")
            .OnDisplaying(context =>
            {
                var shape = context.Shape;
                var contentItem = shape.GetContentItem();

                if (contentItem != null)
                {
                    shape.AddAlternates(ContentShapeAlternatesFactory.GetAlternates(contentItem.ContentType, shape.DisplayType));
                }
            });

        // This shapes provides a way to lazily load a content item render it in any display type.
        builder.Describe("ContentItem")
            .OnDisplaying(async context =>
            {
                var content = context.Shape.GetModel<ContentItemByHandleViewModel>();

                if (string.IsNullOrEmpty(content?.Handle))
                {
                    return;
                }

                var contentManager = context.ServiceProvider.GetRequiredService<IContentManager>();
                var handleManager = context.ServiceProvider.GetRequiredService<IContentHandleManager>();
                var displayManager = context.ServiceProvider.GetRequiredService<IContentItemDisplayManager>();
                var updateModelAccessor = context.ServiceProvider.GetRequiredService<IUpdateModelAccessor>();

                var contentItemId = await handleManager.GetContentItemIdAsync(content.Handle);

                if (string.IsNullOrEmpty(contentItemId))
                {
                    return;
                }

                var contentItem = await contentManager.GetAsync(contentItemId);

                if (contentItem == null)
                {
                    return;
                }

                content.ContentItem = contentItem;

                var displayShape = await displayManager.BuildDisplayAsync(contentItem, updateModelAccessor.ModelUpdater, content.DisplayType);

                if (!string.IsNullOrEmpty(content.Alternate))
                {
                    displayShape.AddAlternate(content.Alternate);
                }

                context.Shape.Add(displayShape);
            });

        return ValueTask.CompletedTask;
    }
}
