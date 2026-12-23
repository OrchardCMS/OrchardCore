using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;

namespace OrchardCore.ContentTypes.ViewModels;

/// <summary>
/// The model of the <c>ContentCard</c> shape, which renders the editor or the preview of a content item that belongs to
/// a collection, such as a widget of a flow.
/// </summary>
public class ContentCardViewModel
{
    /// <summary>
    /// The object that validates the editor.
    /// </summary>
    public IUpdateModel Updater { get; set; }

    /// <summary>
    /// The name of the part that holds the collection, which is used in the alternates of the card.
    /// </summary>
    public string CollectionShapeType { get; set; }

    public ContentItem ContentItem { get; set; }

    /// <summary>
    /// Whether to render the editor of the content item instead of its preview.
    /// </summary>
    public bool BuildEditor { get; set; }

    /// <summary>
    /// Whether the content item was just added to the collection.
    /// </summary>
    public bool IsNew { get; set; }

    public string ParentContentType { get; set; }

    /// <summary>
    /// The name given to the part that holds the collection in the parent content type.
    /// </summary>
    public string CollectionPartName { get; set; }

    public IEnumerable<ContentTypeDefinition> ContainedContentTypes { get; set; }
    public string TargetId { get; set; }
    public bool Inline { get; set; }
    public bool CanMove { get; set; }
    public bool CanDelete { get; set; }
    public bool CanInsert { get; set; } = true;
    public string PrefixValue { get; set; }
    public string PrefixesName { get; set; }
    public string PrefixesId { get; set; }
    public string ContentTypesName { get; set; }
    public string ContentTypesId { get; set; }
    public string ContentItemsName { get; set; }
    public string ContentItemsId { get; set; }
    public string ZonesName { get; set; }
    public string ZonesId { get; set; }
    public string ZoneValue { get; set; }
    public int? ColumnSize { get; set; }
    public string HtmlFieldPrefix { get; set; }

    /// <summary>
    /// The editor of the content item, without the zones that belong to the page.
    /// </summary>
    public Shape ContentEditor { get; set; }

    /// <summary>
    /// The content item rendered with the <see cref="DisplayType"/>.
    /// </summary>
    public Shape ContentPreview { get; set; }

    /// <summary>
    /// The "Footer" zone of the editor.
    /// </summary>
    public Shape Footer { get; set; }

    /// <summary>
    /// The display type of the preview. The default is <c>Detail</c>.
    /// </summary>
    public string DisplayType { get; set; }
}
