using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.ViewModels;
using OrchardCore.Localization.Data;
using OrchardCore.Modules;
using OrchardCore.Mvc.Utilities;

namespace OrchardCore.DisplayManagement.Shapes;

[Feature(Application.DefaultFeatureId)]
public class GroupShapes : IShapeAttributeProvider
{
    /// <summary>
    /// The property set on the shapes of the cards of a tab that is rendered in a tab pane, so that a theme can draw
    /// them without a frame of their own: the tab pane already frames them.
    /// </summary>
    public const string InTabPaneProperty = "InTabPane";

    private readonly IStringLocalizerFactory _localizerFactory;
    private readonly IDataLocalizer _dataLocalizer;

    public GroupShapes(IStringLocalizerFactory localizerFactory, IDataLocalizer dataLocalizer)
    {
        _localizerFactory = localizerFactory;
        _dataLocalizer = dataLocalizer;
    }

    [Shape]
    public IHtmlContent AdminTabs(IShape shape)
    {
        var tabsGrouping = shape.GetProperty<IList<IGrouping<string, object>>>("Tabs");
        if (tabsGrouping == null)
        {
            return HtmlString.Empty;
        }

        var tabs = tabsGrouping.ToArray();
        if (tabs.Length == 0)
        {
            return HtmlString.Empty;
        }

        var tagBuilder = shape.GetTagBuilder("ul");
        var identifier = shape.GetProperty<string>("Identifier");
        tagBuilder.AddCssClass("nav nav-tabs flex-column flex-md-row");
        tagBuilder.Attributes["role"] = "tablist";

        var tabIndex = 0;
        foreach (var tab in tabs)
        {
            var linkTag = new TagBuilder("li");
            linkTag.AddCssClass("nav-item");

            if (tabIndex != tabs.Length - 1)
            {
                linkTag.AddCssClass("pe-md-2");
            }

            var aTag = new TagBuilder("a");
            aTag.AddCssClass("nav-item nav-link");

            if (tabIndex == 0)
            {
                aTag.AddCssClass("active");
            }

            var tabId = $"tab-{tab.Key}-{identifier}".HtmlClassify();

            aTag.Attributes["href"] = '#' + tabId;
            aTag.Attributes["data-bs-toggle"] = "tab";
            aTag.Attributes["role"] = "tab";
            aTag.Attributes["aria-controls"] = tabId;
            aTag.Attributes["aria-selected"] = "false";

            // The name stays the identifier of the tab, only its caption is translated.
            aTag.InnerHtml.Append(TabAndCardNames.GetTabCaption(tab, _localizerFactory, _dataLocalizer));

            linkTag.InnerHtml.AppendHtml(aTag);
            tagBuilder.InnerHtml.AppendHtml(linkTag);
            tabIndex++;
        }

        return tagBuilder;
    }

    [Shape]
    public async Task<IHtmlContent> Card(IDisplayHelper displayAsync, GroupingViewModel shape)
    {
        var tagBuilder = shape.GetTagBuilder("div");
        tagBuilder.AddCssClass("card-body");
        shape.Metadata.Alternates.Clear();
        shape.Metadata.Type = "ColumnGrouping";

        tagBuilder.InnerHtml.AppendHtml(await displayAsync.ShapeExecuteAsync(shape));
        var cardIdPrefix = $"card-{shape.Identifier}-{shape.Grouping.Key}".HtmlClassify();

        var cardTag = new TagBuilder("div");
        cardTag.AddCssClass("card mb-2");

        var headerArrowTag = new TagBuilder("div");
        headerArrowTag.AddCssClass("card-header");
        headerArrowTag.Attributes["id"] = $"heading-{cardIdPrefix}";

        var headerTitleTag = new TagBuilder("h5");
        headerTitleTag.AddCssClass("float-start mb-0 mt-1");
        headerTitleTag.InnerHtml.Append(TabAndCardNames.GetCardCaption(shape.Grouping, _localizerFactory, _dataLocalizer));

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

        var bodyTag = new TagBuilder("div");
        bodyTag.AddCssClass("collapse show");
        bodyTag.Attributes["id"] = $"collapse-{cardIdPrefix}";

        bodyTag.InnerHtml.AppendHtml(tagBuilder);
        cardTag.InnerHtml.AppendHtml(headerArrowTag);
        cardTag.InnerHtml.AppendHtml(bodyTag);

        return cardTag;
    }

    [Shape]
    public static async Task<IHtmlContent> CardContainer(IDisplayHelper displayAsync, GroupViewModel shape)
    {
        var tagBuilder = shape.GetTagBuilder("div");
        tagBuilder.AddCssClass("mb-3");

        foreach (var card in shape.Items.OfType<IShape>())
        {
            tagBuilder.InnerHtml.AppendHtml(await displayAsync.ShapeExecuteAsync(card));
        }

        return tagBuilder;
    }

    [Shape]
    public static async Task<IHtmlContent> Column(IDisplayHelper displayAsync, GroupViewModel shape)
    {
        var tagBuilder = shape.GetTagBuilder("div");
        foreach (var column in shape.Items)
        {
            tagBuilder.InnerHtml.AppendHtml(await displayAsync.ShapeExecuteAsync((IShape)column));
        }

        return tagBuilder;
    }

    [Shape]
    public static async Task<IHtmlContent> ColumnContainer(IDisplayHelper displayAsync, GroupViewModel shape)
    {
        var tagBuilder = shape.GetTagBuilder("div");
        tagBuilder.AddCssClass("row");

        foreach (var column in shape.Items)
        {
            tagBuilder.InnerHtml.AppendHtml(await displayAsync.ShapeExecuteAsync((IShape)column));
        }

        return tagBuilder;
    }

    [Shape]
    public static async Task<IHtmlContent> Tab(IDisplayHelper displayAsync, GroupingViewModel shape)
    {
        var tagBuilder = shape.GetTagBuilder("div");
        tagBuilder.Attributes["id"] = $"tab-{shape.Grouping.Key}-{shape.Identifier}".HtmlClassify();
        tagBuilder.AddCssClass("tab-pane fade");

        // Lets the cards of the tab know that a tab pane frames them (see the Card shape of the admin theme).
        shape.Properties[GroupShapes.InTabPaneProperty] = true;

        // Morphing this shape to a grouping shape to keep Model untouched.
        shape.Metadata.Alternates.Clear();
        shape.Metadata.Type = "CardGrouping";

        tagBuilder.InnerHtml.AppendHtml(await displayAsync.ShapeExecuteAsync(shape));

        return tagBuilder;
    }

    [Shape]
    public static async Task<IHtmlContent> TabContainer(IDisplayHelper displayAsync, GroupingsViewModel shape, IShapeFactory shapeFactory)
    {
        var localNavigation = await shapeFactory.CreateAsync("LocalNavigation", Arguments.From(new LocalNavigationArguments
        {
            Identifier = shape.Identifier,
            Tabs = shape.Groupings,
        }));

        var htmlContentBuilder = new HtmlContentBuilder();
        htmlContentBuilder.AppendHtml(await displayAsync.ShapeExecuteAsync(localNavigation));

        var tagBuilder = shape.GetTagBuilder("div");
        tagBuilder.AddCssClass("tab-content");

        htmlContentBuilder.AppendHtml(tagBuilder);

        var first = true;
        foreach (var tab in shape.Items.OfType<IShape>())
        {
            if (first)
            {
                first = false;
                tab.Classes.Add("show active");
            }

            tagBuilder.InnerHtml.AppendHtml(await displayAsync.ShapeExecuteAsync(tab));
        }

        return htmlContentBuilder;
    }

    [Shape]
    public static Task<IHtmlContent> LocalNavigation(IDisplayHelper displayAsync, IShape shape)
    {
        // Morphing this shape to keep Model untouched.
        shape.Metadata.Alternates.Clear();
        shape.Metadata.Type = "AdminTabs";

        return displayAsync.ShapeExecuteAsync(shape);
    }
}

[GenerateArguments]
internal sealed partial class LocalNavigationArguments
{
    public string Identifier { get; set; }
    public IGrouping<string, object>[] Tabs { get; set; }
}
