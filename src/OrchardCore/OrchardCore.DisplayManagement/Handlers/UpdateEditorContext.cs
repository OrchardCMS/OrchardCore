using OrchardCore.DisplayManagement.ModelBinding;

namespace OrchardCore.DisplayManagement.Handlers;

public class UpdateEditorContext : BuildEditorContext
{
    public UpdateEditorContext(Shape shape, string groupId, bool isNew, string htmlFieldPrefix, Shape layout, IUpdateModel updater)
        : base(shape, groupId, isNew, htmlFieldPrefix, layout, updater)
    {
    }
}
