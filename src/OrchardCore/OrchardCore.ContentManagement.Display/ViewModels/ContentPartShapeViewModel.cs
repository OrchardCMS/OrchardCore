using OrchardCore.ContentManagement.Metadata.Models;

namespace OrchardCore.ContentManagement.Display.ViewModels;

/// <summary>
/// The model of the shapes that contain the fields of a content part: <c>ContentPart</c>, for the parts that are only
/// defined in the content definition, and <c>ContentPart_Edit</c>.
/// </summary>
public class ContentPartShapeViewModel : ContentPartViewModel
{
    /// <summary>
    /// The definition of the part in its content type.
    /// </summary>
    public ContentTypePartDefinition ContentTypePartDefinition { get; set; }
}
