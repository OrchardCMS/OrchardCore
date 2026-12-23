using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;

namespace OrchardCore.Navigation;

/// <summary>
/// The model of the <c>Navigation</c> shape, whose items are <c>NavigationItem</c> shapes.
/// </summary>
public class NavigationViewModel
{
    /// <summary>
    /// The name of the menu, given to the navigation providers. e.g., <c>admin</c>.
    /// </summary>
    public string MenuName { get; set; }
}

/// <summary>
/// The model of the <c>NavigationItem</c>, <c>NavigationItemLink</c> and <c>NavigationItemText</c> shapes. The items of
/// the shape are the ones of the next level of the menu.
/// </summary>
public class NavigationItemViewModel
{
    /// <summary>
    /// The text of the item.
    /// </summary>
    public LocalizedString Text { get; set; }

    /// <summary>
    /// The resolved URL of the item.
    /// </summary>
    public string Href { get; set; }

    /// <summary>
    /// The target of the link.
    /// </summary>
    public string Target { get; set; }

    /// <summary>
    /// The URL the item was defined with.
    /// </summary>
    public string Url { get; set; }

    /// <summary>
    /// Whether the item links to its first child.
    /// </summary>
    public bool LinkToFirstChild { get; set; }

    /// <summary>
    /// The route values the item was defined with.
    /// </summary>
    public RouteValueDictionary RouteValues { get; set; }

    /// <summary>
    /// The item of the menu.
    /// </summary>
    public MenuItem Item { get; set; }

    /// <summary>
    /// The model of the menu the item belongs to.
    /// </summary>
    public NavigationViewModel Menu { get; set; }

    /// <summary>
    /// The model of the item that contains this one, or <see langword="null"/> for an item of the first level.
    /// </summary>
    public NavigationItemViewModel Parent { get; set; }

    /// <summary>
    /// The level of the item, the first one being 1.
    /// </summary>
    public int Level { get; set; }

    /// <summary>
    /// The priority of the item when several ones match the current page.
    /// </summary>
    public int Priority { get; set; }

    /// <summary>
    /// Whether the item is local navigation.
    /// </summary>
    public bool Local { get; set; }

    /// <summary>
    /// Identifies the item, from its text and the ones of its parents.
    /// </summary>
    public string Hash { get; set; }

    /// <summary>
    /// How much the URL of the item matches the one of the current page.
    /// </summary>
    public int Score { get; set; }

    /// <summary>
    /// Whether the item, or one it contains, links to the current page.
    /// </summary>
    public bool Selected { get; set; }
}
