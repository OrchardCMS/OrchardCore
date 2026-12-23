using Microsoft.AspNetCore.Mvc.Rendering;

namespace OrchardCore.DisplayManagement.ViewModels;

/// <summary>
/// The model of the <c>List</c> shape, that renders its items in a HTML list.
/// </summary>
public class ListViewModel
{
    /// <summary>
    /// The items to render, or <see langword="null"/> to render the ones of the shape.
    /// </summary>
    public IEnumerable<Shape> Items { get; set; }

    /// <summary>
    /// The name of the element of each item, or <see langword="null"/> to use <c>li</c>.
    /// </summary>
    public string ItemTagName { get; set; }

    /// <summary>
    /// The CSS classes of each item.
    /// </summary>
    public IList<string> ItemClasses { get; set; } = [];

    /// <summary>
    /// The attributes of each item.
    /// </summary>
    public IDictionary<string, string> ItemAttributes { get; set; } = new Dictionary<string, string>();

    /// <summary>
    /// The CSS class of the first item, or <see langword="null"/> to use <c>first</c>.
    /// </summary>
    public string FirstClass { get; set; }

    /// <summary>
    /// The CSS class of the last item, or <see langword="null"/> to use <c>last</c>.
    /// </summary>
    public string LastClass { get; set; }
}

/// <summary>
/// The model of an item of a <c>List</c> shape whose template alters the element that contains it.
/// </summary>
public interface IListItemViewModel
{
    /// <summary>
    /// The element that contains the item, for instance to add a CSS class to it. The list sets it before it renders
    /// the item.
    /// </summary>
    TagBuilder Tag { get; set; }
}
