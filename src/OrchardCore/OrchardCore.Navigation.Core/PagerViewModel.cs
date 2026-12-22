using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Routing;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ViewModels;

namespace OrchardCore.Navigation;

/// <summary>
/// The settings shared by the <c>Pager</c> and <c>PagerSlim</c> shapes, which render their links with a <c>List</c>
/// shape.
/// </summary>
public abstract class PagerViewModelBase : ListViewModel
{
    /// <summary>
    /// The identifier of the pager, used by the alternates of its shapes. It is also the name of the query string
    /// parameter that contains the page number, which is <c>pagenum</c> by default.
    /// </summary>
    public string PagerId { get; set; }

    /// <summary>
    /// The number of items per page.
    /// </summary>
    public int PageSize { get; set; }

    /// <summary>
    /// The content of the link to the previous page.
    /// </summary>
    public object PreviousText { get; set; }

    /// <summary>
    /// The content of the link to the next page.
    /// </summary>
    public object NextText { get; set; }

    /// <summary>
    /// The route values of the links, in addition to the ones of the request.
    /// </summary>
    public RouteValueDictionary RouteValues { get; set; }

    /// <summary>
    /// The values added to the links, for instance to their query string.
    /// </summary>
    public IDictionary<string, string> UrlParams { get; set; }

    /// <summary>
    /// Whether the pager renders the selector of the number of items per page, when the site allows it. A page that
    /// renders the selector itself turns it off.
    /// </summary>
    public bool ShowPageSizeSelector { get; set; } = true;
}

/// <summary>
/// The model of the <c>Pager</c> shape, which links to the pages by their number.
/// </summary>
public class PagerViewModel : PagerViewModelBase
{
    /// <summary>
    /// The number of the current page.
    /// </summary>
    public int Page { get; set; }

    /// <summary>
    /// The number of items in all the pages.
    /// </summary>
    public double TotalItemCount { get; set; }

    /// <summary>
    /// The number of page numbers to render, 7 by default.
    /// </summary>
    public int? Quantity { get; set; }

    /// <summary>
    /// The content of the link to the first page.
    /// </summary>
    public object FirstText { get; set; }

    /// <summary>
    /// The content of the link to the last page.
    /// </summary>
    public object LastText { get; set; }

    /// <summary>
    /// The content rendered in place of the page numbers that are not rendered.
    /// </summary>
    public object GapText { get; set; }

    /// <summary>
    /// Whether the link to the next page is enabled on the last page.
    /// </summary>
    public bool ShowNext { get; set; }
}

/// <summary>
/// The model of the <c>PagerSlim</c> shape, which only links to the previous and the next pages.
/// </summary>
public class PagerSlimViewModel : PagerViewModelBase
{
    /// <summary>
    /// The value that identifies the previous page, or <see langword="null"/> on the first page.
    /// </summary>
    public string Before { get; set; }

    /// <summary>
    /// The value that identifies the next page, or <see langword="null"/> on the last page.
    /// </summary>
    public string After { get; set; }

    /// <summary>
    /// The CSS class of the item of the previous page.
    /// </summary>
    public string PreviousClass { get; set; }

    /// <summary>
    /// The CSS class of the item of the next page.
    /// </summary>
    public string NextClass { get; set; }
}

/// <summary>
/// The model of the <c>ActionLink</c> shape, which links to an action.
/// </summary>
public class ActionLinkViewModel
{
    /// <summary>
    /// The content of the link.
    /// </summary>
    public object Value { get; set; }

    /// <summary>
    /// The route values of the link, including its action and its controller.
    /// </summary>
    public RouteValueDictionary RouteValues { get; set; }

    /// <summary>
    /// Whether the link is rendered without its URL.
    /// </summary>
    public bool Disabled { get; set; }
}

/// <summary>
/// The model of the shapes of the links of a pager, for instance <c>Pager_Next</c>, which are rendered with a
/// <c>Pager_Link</c> shape.
/// </summary>
public class PagerLinkViewModel : ActionLinkViewModel, IListItemViewModel
{
    /// <summary>
    /// The model of the pager.
    /// </summary>
    public PagerViewModelBase Pager { get; set; }

    /// <inheritdoc />
    public TagBuilder Tag { get; set; }
}

/// <summary>
/// The model of the <c>Pager_PageSizeSelector</c> shape, which selects the number of items per page.
/// </summary>
public class PageSizeSelectorViewModel
{
    /// <summary>
    /// The numbers of items per page, each value being the URL of the page with this number of items.
    /// </summary>
    public IList<SelectListItem> PageSizes { get; set; }

    /// <summary>
    /// The number of items per page.
    /// </summary>
    public int CurrentPageSize { get; set; }
}
