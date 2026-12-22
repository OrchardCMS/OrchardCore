using OrchardCore.DisplayManagement.ModelBinding;

namespace OrchardCore.DisplayManagement.Handlers;

public class BuildDisplayContext : BuildShapeContext
{
    public BuildDisplayContext(Shape shape, string displayType, string groupId, Shape layout, IUpdateModel updater)
        : base(shape, groupId, layout, updater)
    {
        DisplayType = displayType;
    }

    public string DisplayType { get; private set; }
}
