namespace OrchardCore.ContentManagement.Display.ViewModels;

/// <summary>
/// The model of the shapes that only need a content part.
/// </summary>
public class ContentPartViewModel : IContent
{
    public ContentPartViewModel()
    {
    }

    public ContentPartViewModel(ContentPart contentPart)
    {
        ContentPart = contentPart;
    }

    /// <summary>
    /// The content part.
    /// </summary>
    public ContentPart ContentPart { get; set; }

    /// <summary>
    /// The content item of the part.
    /// </summary>
    public ContentItem ContentItem => ContentPart?.ContentItem;
}
