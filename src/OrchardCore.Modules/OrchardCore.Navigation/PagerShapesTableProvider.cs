#pragma warning disable CA1707 // Remove the underscores from member name

using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Html;
using OrchardCore.DisplayManagement.Utilities;
using OrchardCore.DisplayManagement.ViewModels;

namespace OrchardCore.Navigation;

public class PagerShapesTableProvider : ShapeTableProvider
{
    private static readonly AlternateCache<(string ShapeType, string PagerId)> s_alternates = new(static key => [key.ShapeType + "__" + key.PagerId.EncodeAlternateElement()]);

    private static readonly string[] s_linkTypes =
    [
        "Pager_Gap",
        "Pager_First",
        "Pager_Previous",
        "Pager_Next",
        "Pager_Last",
        "Pager_CurrentPage",
    ];

    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        // Pager__[PagerId] e.g. Pager-MyPager.cshtml, and Pager_Links__[PagerId] e.g. Pager-MyPager.Links.cshtml
        builder.Describe("Pager").OnDisplaying(context => AddAlternates(context.Shape, "Pager", context.Shape.GetModel<PagerViewModel>()));
        builder.Describe("PagerSlim").OnDisplaying(context => AddAlternates(context.Shape, "Pager", context.Shape.GetModel<PagerSlimViewModel>()));
        builder.Describe("Pager_Links").OnDisplaying(context => AddAlternates(context.Shape, "Pager_Links", context.Shape.GetModel<PagerViewModel>()));

        foreach (var shapeType in s_linkTypes)
        {
            // e.g. Pager_Next__[PagerId]
            builder.Describe(shapeType).OnDisplaying(context => AddAlternates(context.Shape, shapeType, context.Shape.GetModel<PagerLinkViewModel>()?.Pager));
        }

        return ValueTask.CompletedTask;
    }

    private static void AddAlternates(Shape shape, string shapeType, PagerViewModelBase pager)
    {
        if (!string.IsNullOrEmpty(pager?.PagerId))
        {
            shape.AddAlternates(s_alternates.Get((shapeType, pager.PagerId)));
        }
    }
}

public class PagerShapes : IShapeAttributeProvider
{
    protected readonly IStringLocalizer S;

    public PagerShapes(IStringLocalizer<PagerShapes> localizer)
    {
        S = localizer;
    }

    [Shape]
    public static ValueTask Pager(ShapeRenderContext context)
        => context.RenderAsync(context.Shape.WithType("Pager_Links"));

    [Shape]
    public ValueTask Pager_Links(ShapeRenderContext context)
    {
        var pager = context.GetModel<PagerViewModel>();
        var page = Math.Max(pager.Page, 1);
        var totalPageCount = pager.PageSize > 0 ? (int)Math.Ceiling(pager.TotalItemCount / pager.PageSize) : 1;

        if (totalPageCount < 2)
        {
            // Still offer the page size selector so the user can change how many items are displayed.
            return RenderAsync(context, pager, list: null);
        }

        var list = CreateList(context.Shape, pager);
        var noFollow = IsNoFollow(context.Shape);
        var numberOfPagesToShow = pager.Quantity is null or < 0 ? 7 : pager.Quantity.Value;
        var firstPage = Math.Max(1, page - (numberOfPagesToShow / 2));
        var lastPage = Math.Min(totalPageCount, page + (numberOfPagesToShow / 2));
        var pageKey = string.IsNullOrEmpty(pager.PagerId) ? "pagenum" : pager.PagerId;
        var baseValues = GetRouteValues(context, pager);

        AddLink("Pager_First", pager.FirstText ?? S["<<"], 1, disabled: page < 2);
        AddLink("Pager_Previous", pager.PreviousText ?? S["<"], page - 1, disabled: page < 2);

        if (numberOfPagesToShow > 0)
        {
            if (firstPage > 1)
            {
                AddLink("Pager_Gap", pager.GapText ?? S["..."], page - 1);
            }

            for (var number = firstPage; number <= lastPage && lastPage > 1; number++)
            {
                if (number == page)
                {
                    AddLink("Pager_CurrentPage", number, number);
                }
                else
                {
                    AddLink("Pager_Link", number, number).Attributes["rel"] = noFollow ? "no-follow" : number > page ? "next" : "prev";
                }
            }

            if (lastPage < totalPageCount)
            {
                AddLink("Pager_Gap", pager.GapText ?? S["..."], lastPage);
            }
        }

        AddLink("Pager_Next", pager.NextText ?? S[">"], page + 1, disabled: page >= totalPageCount && !pager.ShowNext);
        AddLink("Pager_Last", pager.LastText ?? S[">>"], totalPageCount, disabled: page >= totalPageCount);

        return RenderAsync(context, pager, list);

        Shape AddLink(string shapeType, object value, int number, bool disabled = false)
        {
            var routeValues = new RouteValueDictionary(baseValues);

            if (number > 1)
            {
                routeValues[pageKey] = number;
            }
            else
            {
                // To keep from having "pagenum=1" in the query string.
                routeValues.Remove(pageKey);
            }

            var link = new Shape(shapeType, new PagerLinkViewModel
            {
                Value = value,
                RouteValues = routeValues,
                Pager = pager,
                Disabled = disabled,
            });

            if (noFollow && shapeType != "Pager_Gap")
            {
                link.Attributes["rel"] = "no-follow";
            }

            list.Add(link);

            return link;
        }
    }

    [Shape]
    public ValueTask PagerSlim(ShapeRenderContext context)
    {
        var pager = context.GetModel<PagerSlimViewModel>();
        var list = CreateList(context.Shape, pager);
        var noFollow = IsNoFollow(context.Shape);
        var baseValues = GetRouteValues(context, pager);

        if (pager.Before is not null)
        {
            AddLink("Pager_Previous", pager.PreviousText ?? S["<"], "before", pager.Before, "after");
            list.GetModel<ListViewModel>().FirstClass = pager.PreviousClass;
        }

        if (pager.After is not null)
        {
            AddLink("Pager_Next", pager.NextText ?? S[">"], "after", pager.After, "before");
            list.GetModel<ListViewModel>().LastClass = pager.NextClass;
        }

        return RenderAsync(context, pager, list);

        void AddLink(string shapeType, object value, string key, string keyValue, string otherKey)
        {
            var routeValues = new RouteValueDictionary(baseValues)
            {
                [key] = keyValue,
            };

            routeValues.Remove(otherKey);

            var link = new Shape(shapeType, new PagerLinkViewModel
            {
                Value = value,
                RouteValues = routeValues,
                Pager = pager,
            });

            if (noFollow)
            {
                link.Attributes["rel"] = "no-follow";
            }

            list.Add(link);
        }
    }

    [Shape]
    public static ValueTask Pager_First(ShapeRenderContext context) => RenderLinkAsync(context);

    [Shape]
    public static ValueTask Pager_Previous(ShapeRenderContext context) => RenderLinkAsync(context, rel: "prev");

    [Shape]
    public static ValueTask Pager_CurrentPage(ShapeRenderContext context) => RenderLinkAsync(context, itemClass: "active");

    [Shape]
    public static ValueTask Pager_Next(ShapeRenderContext context) => RenderLinkAsync(context, rel: "next");

    [Shape]
    public static ValueTask Pager_Last(ShapeRenderContext context) => RenderLinkAsync(context);

    [Shape]
    public static ValueTask Pager_Gap(ShapeRenderContext context) => RenderLinkAsync(context, itemClass: "disabled");

    [Shape]
    public static ValueTask Pager_Link(ShapeRenderContext context)
        => context.RenderAsync(context.Shape.WithType("ActionLink"));

    [Shape]
    public static ValueTask ActionLink(ShapeRenderContext context)
    {
        var link = context.GetModel<ActionLinkViewModel>();
        var tag = context.Shape.GetTagBuilder("a");

        if (link.Disabled)
        {
            (link as IListItemViewModel)?.Tag?.AddCssClass("disabled");

            tag.Attributes.Remove("href");
            tag.Attributes.Remove("rel");
        }
        else
        {
            var viewContext = context.Services.GetRequiredService<ViewContextAccessor>().ViewContext;
            var urlHelper = context.Services.GetRequiredService<IUrlHelperFactory>().GetUrlHelper(viewContext);
            var routeValues = link.RouteValues ?? [];

            tag.Attributes["href"] = urlHelper.Action((string)routeValues["action"], (string)routeValues["controller"], routeValues);
        }

        if (link.Value is not null)
        {
            tag.InnerHtml.AppendHtml(link.Value as IHtmlContent ?? new HtmlContentString(Convert.ToString(link.Value, CultureInfo.CurrentCulture)));
        }

        context.Write(tag);

        return ValueTask.CompletedTask;
    }

    // Default "Items per page" selector, so every theme can render a pager with page size selection
    // enabled. It is framework agnostic, themes provide a "Pager_PageSizeSelector" template to style it.
    [Shape]
    public ValueTask Pager_PageSizeSelector(ShapeRenderContext context)
    {
        var pageSizes = context.GetModel<PageSizeSelectorViewModel>()?.PageSizes;

        if (pageSizes is not { Count: > 0 })
        {
            return ValueTask.CompletedTask;
        }

        var labelText = S["Items per page"].Value;

        var label = new TagBuilder("label");
        label.InnerHtml.Append(labelText);

        var select = new TagBuilder("select");
        select.Attributes["aria-label"] = labelText;
        select.Attributes["onchange"] = "if (this.value) { window.location.href = this.value; }";

        foreach (var item in pageSizes)
        {
            var option = new TagBuilder("option");
            option.Attributes["value"] = item.Value;

            if (item.Selected)
            {
                option.Attributes["selected"] = "selected";
            }

            option.InnerHtml.Append(item.Text);
            select.InnerHtml.AppendHtml(option);
        }

        var wrapper = new TagBuilder("div");
        wrapper.AddCssClass("pager-page-size");
        wrapper.InnerHtml.AppendHtml(label);
        wrapper.InnerHtml.AppendHtml(select);

        context.Write(wrapper);

        return ValueTask.CompletedTask;
    }

    // Renders the links, followed by the customizable "Pager_PageSizeSelector" shape.
    private static async ValueTask RenderAsync(ShapeRenderContext context, PagerViewModelBase pager, Shape list)
    {
        // A page that renders the selector itself, e.g. an admin list placing it through its layout, turns
        // the one built into the pager off.
        var pageSizeSelector = pager.ShowPageSizeSelector ? PageSizeSelector.CreateShape(context.Services, pager.PageSize) : null;

        if (pageSizeSelector is null)
        {
            await context.RenderAsync(list);

            return;
        }

        var wrapper = new TagBuilder("div");
        wrapper.AddCssClass("pager-wrapper d-flex flex-wrap align-items-center justify-content-between gap-2");

        context.Write(wrapper.RenderStartTag());
        await context.RenderAsync(list);
        await context.RenderAsync(pageSizeSelector);
        context.Write(wrapper.RenderEndTag());
    }

    // The links are rendered by a list of its own, so that the pager can be rendered several times.
    private static Shape CreateList(Shape pagerShape, PagerViewModelBase pager)
    {
        var list = new Shape("List", new ListViewModel
        {
            ItemTagName = pager.ItemTagName,
            ItemClasses = pager.ItemClasses,
            ItemAttributes = pager.ItemAttributes,
            FirstClass = pager.FirstClass,
            LastClass = pager.LastClass,
        })
        {
            Id = pagerShape.Id,
            TagName = pagerShape.TagName,
        };

        foreach (var className in pagerShape.Classes)
        {
            list.Classes.Add(className);
        }

        list.Classes.Add("pager");
        list.Classes.Add("pagination");

        foreach (var (name, value) in pagerShape.Attributes)
        {
            list.Attributes[name] = value;
        }

        return list;
    }

    private static ValueTask RenderLinkAsync(ShapeRenderContext context, string rel = null, string itemClass = null)
    {
        if (rel is not null)
        {
            context.Shape.Attributes.TryAdd("rel", rel);
        }

        if (itemClass is not null)
        {
            context.GetModel<PagerLinkViewModel>().Tag?.AddCssClass(itemClass);
        }

        return context.RenderAsync(context.Shape.WithType("Pager_Link"));
    }

    private static bool IsNoFollow(Shape shape)
        => shape.Attributes.TryGetValue("rel", out var rel) && rel == "no-follow";

    private static RouteValueDictionary GetRouteValues(ShapeRenderContext context, PagerViewModelBase pager)
    {
        var viewContext = context.Services.GetRequiredService<ViewContextAccessor>().ViewContext;
        var routeValues = new RouteValueDictionary(viewContext.RouteData.Values);

        if (context.Services.GetService<IHttpContextAccessor>()?.HttpContext is { } httpContext)
        {
            foreach (var (key, value) in httpContext.Request.Query)
            {
                routeValues.TryAdd(key, value);
            }
        }

        // Specific cross-requests route values can be passed to the shape directly (e.g., OrchardCore.Users).
        foreach (var (key, value) in pager.RouteValues ?? [])
        {
            routeValues[key] = value;
        }

        // Allows to pass custom url params to Pager.
        if (pager.UrlParams is not null)
        {
            foreach (var (key, value) in pager.UrlParams)
            {
                routeValues[key] = value;
            }
        }

        return routeValues;
    }
}
