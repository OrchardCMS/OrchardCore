using OrchardCore.DisplayManagement.ModelBinding;

namespace OrchardCore.DisplayManagement.Handlers;

public abstract class BuildShapeContext : IBuildShapeContext
{
    protected BuildShapeContext(Shape shape, string groupId, Shape layout, IUpdateModel updater)
    {
        Shape = shape;
        GroupId = groupId;
        HtmlFieldPrefix = string.Empty;
        Layout = layout;
        FindPlacement = static (shapeType, differentiator, displayType, context) => null;
        Updater = updater;
    }

    /// <inheritdoc />
    public Shape Shape { get; }

    /// <inheritdoc />
    public Shape Layout { get; }

    /// <inheritdoc />
    public string GroupId { get; }

    public string HtmlFieldPrefix { get; protected set; }

    /// <inheritdoc />
    public FindPlacementDelegate FindPlacement { get; set; }

    public IUpdateModel Updater { get; }

    public string DefaultZone { get; set; }

    public string DefaultPosition { get; set; }
}
