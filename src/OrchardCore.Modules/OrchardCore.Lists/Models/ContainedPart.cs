using OrchardCore.ContentManagement;

namespace OrchardCore.Lists.Models;

/// <summary>
/// Attached to a content item instance when it's part of a list.
/// </summary>
public class ContainedPart : ContentPart
{
    /// <summary>
    /// The content item id of the list owning this content item.
    /// </summary>
    public string ListContentItemId { get; set; }

    /// <summary>
    /// The content type of the list owning this content item.
    /// </summary>
    public string ListContentType { get; set; }

    /// <summary>
    /// The name of the list part owning this content item, since a content type can have several ones. When it's empty, the
    /// content item belongs to the default list part of the content type: the one that isn't named, or else the first one.
    /// </summary>
    public string ListPartName { get; set; }

    /// <summary>
    /// The order of this content item in the list.
    /// </summary>
    public int Order { get; set; }
}
