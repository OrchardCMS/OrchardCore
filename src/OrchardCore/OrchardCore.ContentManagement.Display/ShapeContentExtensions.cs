using OrchardCore.DisplayManagement;

namespace OrchardCore.ContentManagement.Display;

/// <summary>
/// Gives access to the content item a shape renders.
/// </summary>
public static class ShapeContentExtensions
{
    /// <summary>
    /// Returns the content item of a shape, or <see langword="null"/> when its model isn't an <see cref="IContent"/>,
    /// such as a content item, a content part, or a view model implementing it.
    /// </summary>
    public static ContentItem GetContentItem(this Shape shape)
        => shape.Model switch
        {
            IContent content => content.ContentItem,
            ShapeArguments arguments => arguments.GetValueOrDefault(nameof(ContentItem)) as ContentItem,
            _ => null,
        };
}
