using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.DisplayManagement.ViewModels;
using OrchardCore.Modules;

namespace OrchardCore.DisplayManagement.Shapes;

[Feature(Application.DefaultFeatureId)]
public sealed class CoreShapes : IShapeAttributeProvider
{
    [Shape]
    public static async ValueTask List(ShapeRenderContext context)
    {
        var model = context.GetModel<ListViewModel>() ?? new ListViewModel();
        var items = model.Items?.ToArray() ?? context.Shape.Items;

        if (items.Count == 0)
        {
            return;
        }

        var listTag = context.Shape.GetTagBuilder("ul");

        context.Write(listTag.RenderStartTag());

        for (var i = 0; i < items.Count; i++)
        {
            var itemTag = new TagBuilder(string.IsNullOrEmpty(model.ItemTagName) ? "li" : model.ItemTagName);

            itemTag.MergeAttributes(model.ItemAttributes, replaceExisting: false);

            foreach (var cssClass in model.ItemClasses)
            {
                itemTag.AddCssClass(cssClass);
            }

            if (i == 0)
            {
                itemTag.AddCssClass(model.FirstClass ?? "first");
            }

            if (i == items.Count - 1)
            {
                itemTag.AddCssClass(model.LastClass ?? "last");
            }

            if (items[i].Model is IListItemViewModel listItem)
            {
                // The item can alter the element, so it is rendered first.
                listItem.Tag = itemTag;
                itemTag.InnerHtml.AppendHtml(await context.CaptureAsync(items[i]));

                context.Write(itemTag);
            }
            else
            {
                context.Write(itemTag.RenderStartTag());
                await context.RenderAsync(items[i]);
                context.Write(itemTag.RenderEndTag());
            }
        }

        context.Write(listTag.RenderEndTag());
    }

    [Shape]
    public static async ValueTask NotifyMessages(ShapeRenderContext context)
    {
        foreach (var entry in context.GetModel<NotifyMessagesViewModel>()?.Entries ?? [])
        {
            await context.RenderAsync(new Shape("Message", entry));
        }
    }

    [Shape]
    public static ValueTask Message(ShapeRenderContext context)
    {
        var entry = context.GetModel<NotifyEntry>();
        var tag = context.Shape.GetTagBuilder("div");

        tag.AddCssClass("message");
        tag.AddCssClass("message-" + entry.Type.ToString().ToLowerInvariant());
        tag.Attributes["role"] = "alert";
        tag.InnerHtml.AppendHtml(entry.Message);

        context.Write(tag);

        return ValueTask.CompletedTask;
    }
}
