using OrchardCore.Data;
using OrchardCore.Data.Documents;

namespace OrchardCore.Templates.Models;

[StoredTypeName("OrchardCore.Templates.Models.TemplatesDocument, OrchardCore.Templates")]
public class TemplatesDocument : Document
{
    public Dictionary<string, Template> Templates { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}

public class Template
{
    public string Content { get; set; }
    public string Description { get; set; }
}
