namespace OrchardCore.DisplayManagement.Layout;

/// <summary>
/// Holds the layout of the current scope.
/// </summary>
/// <remarks>
/// It is scoped, as a layout belongs to a request.
/// </remarks>
public sealed class LayoutAccessor : ILayoutAccessor
{
    /// <inheritdoc />
    public Shape Layout { get; } = new("Layout");
}
