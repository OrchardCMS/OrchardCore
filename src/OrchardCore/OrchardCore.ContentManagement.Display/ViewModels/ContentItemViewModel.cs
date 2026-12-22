namespace OrchardCore.ContentManagement.Display.ViewModels;

/// <summary>
/// The model of the shape of a content item, and of the shapes that only need the content item.
/// </summary>
public class ContentItemViewModel : IContent
{
    public ContentItemViewModel()
    {
    }

    public ContentItemViewModel(ContentItem contentItem)
    {
        ContentItem = contentItem;
    }

    /// <summary>
    /// The content item.
    /// </summary>
    public ContentItem ContentItem { get; set; }

    /// <summary>
    /// The stereotype of the content type, set for the shape of the content item itself.
    /// </summary>
    public string Stereotype { get; set; }
}
