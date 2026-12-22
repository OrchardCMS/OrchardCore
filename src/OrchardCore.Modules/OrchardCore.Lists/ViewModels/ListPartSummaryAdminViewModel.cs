using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata.Models;

namespace OrchardCore.Lists.ViewModels;

public class ListPartSummaryAdminViewModel
{
    public ContentItem ContentItem { get; set; }

    /// <summary>
    /// Gets or sets the technical names of the content types the list can contain.
    /// </summary>
    public string[] ContainedContentTypes { get; set; }

    /// <summary>
    /// Gets or sets the definitions of the content types the list can contain, without the ones that don't exist.
    /// </summary>
    public ContentTypeDefinition[] ContainedContentTypeDefinitions { get; set; } = [];

    /// <summary>
    /// The definition of the list part on the content type of the container.
    /// </summary>
    public ContentTypePartDefinition TypePartDefinition { get; set; }

    /// <summary>
    /// Whether the content type of the container has several list parts.
    /// </summary>
    public bool HasSeveralLists { get; set; }
}
