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
}
