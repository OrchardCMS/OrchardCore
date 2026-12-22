namespace OrchardCore.DisplayManagement.Layout;

/// <summary>
/// Gives access to the layout of the page rendered in the current scope, to add shapes to its zones.
/// </summary>
public interface ILayoutAccessor
{
    /// <summary>
    /// The shape that renders the layout.
    /// </summary>
    /// <example>
    /// <code>
    /// _layoutAccessor.Layout.GetOrAddZone("Footer").Add(new Shape("Copyright"), "10");
    /// </code>
    /// </example>
    Shape Layout { get; }
}
