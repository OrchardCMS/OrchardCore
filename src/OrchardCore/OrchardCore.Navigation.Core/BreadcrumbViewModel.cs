using OrchardCore.DisplayManagement;

namespace OrchardCore.Navigation;

/// <summary>
/// The model of the <c>Breadcrumb</c> shape, whose items are the <c>BreadcrumbItem</c> shapes of the trail.
/// </summary>
public class BreadcrumbViewModel
{
    /// <summary>
    /// The name of the breadcrumb. e.g., <c>ContentsEdit</c>.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// The optional HTML tag of the page title. e.g., <c>h1</c>.
    /// </summary>
    public string Heading { get; set; }

    /// <summary>
    /// The title of the page, which is the text of the current node.
    /// </summary>
    public string Title { get; set; }

    /// <summary>
    /// Whether the trail of nodes is rendered. When <see langword="false"/>, only the page title is rendered.
    /// </summary>
    public bool ShowTrail { get; set; } = true;

    /// <summary>
    /// Creates the <c>Breadcrumb</c> shape of a trail, with one <c>BreadcrumbItem</c> shape per node.
    /// </summary>
    /// <param name="name">The name of the breadcrumb. e.g., <c>ContentsEdit</c>.</param>
    /// <param name="items">The ordered nodes of the trail, with their links and current node already resolved.</param>
    /// <param name="heading">The optional html tag of the page title, rendered from the current node's text. e.g., <c>h1</c>.</param>
    /// <param name="displayType">The optional display type of the trail, which becomes an alternate of every shape it renders. e.g., <c>DetailAdmin</c>.</param>
    /// <param name="showTrail">Whether the trail of nodes is rendered. When <c>false</c>, only the page title is rendered.</param>
    public static Shape CreateShape(string name, IEnumerable<BreadcrumbItem> items, string heading = null, string displayType = null, bool showTrail = true)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(items);

        var itemList = items as IReadOnlyList<BreadcrumbItem> ?? items.ToList();

        // The current node is the last one. It carries the title of the page, which is rendered whether or not the
        // trail is shown, so the shape carries it as well and the template has no node to look it up on.
        var current = itemList.Count > 0 ? itemList[^1] : null;

        displayType = string.IsNullOrEmpty(displayType) ? null : displayType;

        var breadcrumb = new BreadcrumbViewModel
        {
            Name = name,
            Heading = heading,
            ShowTrail = showTrail,
            Title = current?.Text,
        };

        var shape = new Shape("Breadcrumb", breadcrumb) { DisplayType = displayType };

        // A node only renders as part of the trail, so there is nothing to build for it when the trail is hidden.
        if (!showTrail)
        {
            return shape;
        }

        for (var level = 0; level < itemList.Count; level++)
        {
            var item = itemList[level];

            var itemShape = new Shape("BreadcrumbItem", new BreadcrumbItemViewModel
            {
                Item = item,
                Breadcrumb = breadcrumb,
                Text = item.Text,
                Href = item.Href,
                IsCurrent = item.IsCurrent,
                Level = level,
            })
            {
                DisplayType = displayType,
            };

            foreach (var className in item.Classes)
            {
                itemShape.Classes.Add(className);
            }

            shape.Add(itemShape);
        }

        return shape;
    }
}

/// <summary>
/// The model of the <c>BreadcrumbItem</c> shape, a single node of a breadcrumb trail.
/// </summary>
public class BreadcrumbItemViewModel
{
    /// <summary>
    /// The breadcrumb this node belongs to.
    /// </summary>
    public BreadcrumbViewModel Breadcrumb { get; set; }

    /// <summary>
    /// The node being rendered.
    /// </summary>
    public BreadcrumbItem Item { get; set; }

    /// <summary>
    /// The text to display for the node.
    /// </summary>
    public string Text { get; set; }

    /// <summary>
    /// The url the node links to, or <c>null</c> when the node is not a link.
    /// </summary>
    public string Href { get; set; }

    /// <summary>
    /// Whether the node represents the page being rendered.
    /// </summary>
    public bool IsCurrent { get; set; }

    /// <summary>
    /// The zero based index of the node in the trail.
    /// </summary>
    public int Level { get; set; }
}
