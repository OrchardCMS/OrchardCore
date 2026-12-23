using OrchardCore.DisplayManagement.ModelBinding;

namespace OrchardCore.DisplayManagement.Handlers;

public class BuildEditorContext : BuildShapeContext
{
    public BuildEditorContext(Shape shape, string groupId, bool isNew, string htmlFieldPrefix, Shape layout, IUpdateModel updater)
        : base(shape, groupId, layout, updater)
    {
        HtmlFieldPrefix = htmlFieldPrefix;
        IsNew = isNew;
    }

    public bool IsNew { get; set; }
}
