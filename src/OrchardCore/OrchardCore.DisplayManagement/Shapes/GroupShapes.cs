using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.ViewModels;
using OrchardCore.Localization.Data;
using OrchardCore.Modules;
using OrchardCore.Mvc.Utilities;

namespace OrchardCore.DisplayManagement.Shapes;

[Feature(Application.DefaultFeatureId)]
public sealed class GroupShapes : IShapeAttributeProvider
{
    private readonly IStringLocalizerFactory _localizerFactory;
    private readonly IDataLocalizer _dataLocalizer;

    public GroupShapes(IStringLocalizerFactory localizerFactory, IDataLocalizer dataLocalizer)
    {
        _localizerFactory = localizerFactory;
        _dataLocalizer = dataLocalizer;
    }

    [Shape]
    public ValueTask AdminTabs(ShapeRenderContext context)
    {
        var model = context.GetModel<GroupingsViewModel>();
        var tabs = model.Groupings;

        if (tabs.Length == 0)
        {
            return ValueTask.CompletedTask;
        }

        var tagBuilder = context.Shape.GetTagBuilder("ul");

        tagBuilder.AddCssClass("nav nav-tabs flex-column flex-md-row");
        tagBuilder.Attributes["role"] = "tablist";

        for (var i = 0; i < tabs.Length; i++)
        {
            var linkTag = new TagBuilder("li");

            linkTag.AddCssClass("nav-item");

            if (i != tabs.Length - 1)
            {
                linkTag.AddCssClass("pe-md-2");
            }

            var aTag = new TagBuilder("a");

            aTag.AddCssClass("nav-item nav-link");

            if (i == 0)
            {
                aTag.AddCssClass("active");
            }

            var tabId = GetTabId(tabs[i].Key, model.Identifier);

            aTag.Attributes["href"] = '#' + tabId;
            aTag.Attributes["data-bs-toggle"] = "tab";
            aTag.Attributes["role"] = "tab";
            aTag.Attributes["aria-controls"] = tabId;
            aTag.Attributes["aria-selected"] = "false";

            // The name stays the identifier of the tab, only its caption is translated.
            aTag.InnerHtml.Append(TabAndCardNames.GetTabCaption(tabs[i], _localizerFactory, _dataLocalizer));

            linkTag.InnerHtml.AppendHtml(aTag);
            tagBuilder.InnerHtml.AppendHtml(linkTag);
        }

        context.Write(tagBuilder);

        return ValueTask.CompletedTask;
    }

    [Shape]
    public async ValueTask Card(ShapeRenderContext context)
    {
        var model = context.GetModel<GroupingViewModel>();
        var cardIdPrefix = $"card-{model.Identifier}-{model.Grouping.Key}".HtmlClassify();

        var cardTag = new TagBuilder("div");
        cardTag.AddCssClass("card mb-2");

        var headerArrowTag = new TagBuilder("div");
        headerArrowTag.AddCssClass("card-header");
        headerArrowTag.Attributes["id"] = $"heading-{cardIdPrefix}";

        var headerTitleTag = new TagBuilder("h5");
        headerTitleTag.AddCssClass("float-start mb-0 mt-1");
        headerTitleTag.InnerHtml.Append(TabAndCardNames.GetCardCaption(model.Grouping, _localizerFactory, _dataLocalizer));

        var buttonTag = new TagBuilder("button");

        buttonTag.AddCssClass("btn btn-link btn-block text-start float-end");
        buttonTag.Attributes["type"] = "button";
        buttonTag.Attributes["data-bs-toggle"] = "collapse";
        buttonTag.Attributes["data-bs-target"] = $"#collapse-{cardIdPrefix}";
        buttonTag.Attributes["aria-expanded"] = "true";
        buttonTag.Attributes["aria-controls"] = $"collapse-{cardIdPrefix}";

        var buttonIconTag = new TagBuilder("i");
        buttonIconTag.AddCssClass("fa-solid fa-angle-down");
        buttonTag.InnerHtml.AppendHtml(buttonIconTag);

        headerArrowTag.InnerHtml.AppendHtml(headerTitleTag);
        headerArrowTag.InnerHtml.AppendHtml(buttonTag);

        var collapseTag = new TagBuilder("div");
        collapseTag.AddCssClass("collapse show");
        collapseTag.Attributes["id"] = $"collapse-{cardIdPrefix}";

        var bodyTag = context.Shape.GetTagBuilder("div");
        bodyTag.AddCssClass("card-body");

        context.Write(cardTag.RenderStartTag());
        context.Write(headerArrowTag);
        context.Write(collapseTag.RenderStartTag());
        context.Write(bodyTag.RenderStartTag());

        await context.RenderAsync(context.Shape.WithType("ColumnGrouping"));

        context.Write(bodyTag.RenderEndTag());
        context.Write(collapseTag.RenderEndTag());
        context.Write(cardTag.RenderEndTag());
    }

    [Shape]
    public static ValueTask CardContainer(ShapeRenderContext context) => RenderItemsAsync(context, "mb-3");

    [Shape]
    public static ValueTask Column(ShapeRenderContext context) => RenderItemsAsync(context, cssClass: null);

    [Shape]
    public static ValueTask ColumnContainer(ShapeRenderContext context) => RenderItemsAsync(context, "row");

    [Shape]
    public static async ValueTask Tab(ShapeRenderContext context)
    {
        var model = context.GetModel<GroupingViewModel>();
        var tagBuilder = context.Shape.GetTagBuilder("div");

        tagBuilder.Attributes["id"] = GetTabId(model.Grouping.Key, model.Identifier);
        tagBuilder.AddCssClass("tab-pane fade");

        // Lets the cards of the tab know that a tab pane frames them (see the Card shape of the admin theme).
        model.InTabPane = true;

        context.Write(tagBuilder.RenderStartTag());
        await context.RenderAsync(context.Shape.WithType("CardGrouping"));
        context.Write(tagBuilder.RenderEndTag());
    }

    [Shape]
    public static async ValueTask TabContainer(ShapeRenderContext context)
    {
        await context.RenderAsync(new Shape("LocalNavigation", context.Shape.Model));

        var tagBuilder = context.Shape.GetTagBuilder("div");

        tagBuilder.AddCssClass("tab-content");

        if (context.Shape.HasItems)
        {
            context.Shape.Items[0].Classes.Add("show active");
        }

        context.Write(tagBuilder.RenderStartTag());
        await context.RenderItemsAsync();
        context.Write(tagBuilder.RenderEndTag());
    }

    [Shape]
    public static ValueTask LocalNavigation(ShapeRenderContext context)
        => context.RenderAsync(context.Shape.WithType("AdminTabs"));

    private static async ValueTask RenderItemsAsync(ShapeRenderContext context, string cssClass)
    {
        var tagBuilder = context.Shape.GetTagBuilder("div");

        if (cssClass is not null)
        {
            tagBuilder.AddCssClass(cssClass);
        }

        context.Write(tagBuilder.RenderStartTag());
        await context.RenderItemsAsync();
        context.Write(tagBuilder.RenderEndTag());
    }

    private static string GetTabId(string name, string identifier) => $"tab-{name}-{identifier}".HtmlClassify();
}
