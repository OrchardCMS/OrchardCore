using OrchardCore.AdminMenu.Models;
using OrchardCore.ContentManagement.Metadata.Models;

namespace OrchardCore.Contents.AdminNodes;

public class ContentTypesAdminNode : AdminNode
{
    public bool ShowAll { get; set; }

    public string IconClass { get; set; }

    public ContentTypeEntry[] ContentTypes { get; set; } = [];

    /// <summary>
    /// Whether the node adds a menu item for a content type, to the users who can list its content items.
    /// </summary>
    internal bool IncludesContentType(ContentTypeDefinition contentTypeDefinition)
        => ShowAll || ContentTypes.Any(entry => string.Equals(contentTypeDefinition.Name, entry.ContentTypeName, StringComparison.OrdinalIgnoreCase));
}

public class ContentTypeEntry
{
    public string ContentTypeName { get; set; }

    public string ContentTypeDisplayName { get; set; }

    public string IconClass { get; set; }
}
