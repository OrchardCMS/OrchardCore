using OrchardCore.ContentManagement;

namespace OrchardCore.Contents.ViewModels;

/// <summary>
/// The model of the <c>ContentItem</c> shape, which loads a content item from its handle when it is rendered.
/// </summary>
public class ContentItemByHandleViewModel : IContent
{
    /// <summary>
    /// The handle of the content item, for instance <c>alias:about</c>.
    /// </summary>
    public string Handle { get; set; }

    /// <summary>
    /// The display type of the content item, <c>Detail</c> by default.
    /// </summary>
    public string DisplayType { get; set; }

    /// <summary>
    /// An alternate added to the shape of the content item.
    /// </summary>
    public string Alternate { get; set; }

    /// <summary>
    /// The content item, or <see langword="null"/> when it isn't found.
    /// </summary>
    public ContentItem ContentItem { get; set; }
}
