namespace OrchardCore.DisplayManagement.Handlers;

/// <summary>
/// Represents a context object that is used to build and place a list of shape representing
/// something that has to be displayed.
/// </summary>
public interface IBuildShapeContext
{
    /// <summary>
    /// The shape that is built. The shapes of the drivers are added to its zones.
    /// </summary>
    Shape Shape { get; }

    /// <summary>
    /// The layout of the page, for the shapes placed in one of its zones.
    /// </summary>
    Shape Layout { get; }

    /// <summary>
    /// The group of shapes to build, or an empty string.
    /// </summary>
    string GroupId { get; }

    /// <summary>
    /// Finds the placement of a shape.
    /// </summary>
    FindPlacementDelegate FindPlacement { get; set; }
}
