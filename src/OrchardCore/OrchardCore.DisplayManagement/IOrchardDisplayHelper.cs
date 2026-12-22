namespace OrchardCore.DisplayManagement.Razor;

/// <summary>
/// The target of the extension methods that views call with <c>Orchard</c>, for the ones that render shapes.
/// </summary>
public interface IOrchardDisplayHelper : IOrchardHelper
{
    /// <summary>
    /// Renders shapes.
    /// </summary>
    IShapeRenderer ShapeRenderer { get; }
}
