using OrchardCore.DisplayManagement.Implementation;

namespace OrchardCore.DisplayManagement;

/// <summary>
/// Runs around the rendering of each shape, for instance to cache or to measure it.
/// </summary>
/// <remarks>
/// A filter is called for each shape of a page. To change how the shapes of a type are rendered, use its shape
/// descriptor instead, which has no cost for the other ones.
/// </remarks>
public interface IShapeRenderFilter
{
    /// <summary>
    /// Renders a shape, usually by calling <paramref name="next"/>.
    /// </summary>
    /// <param name="shape">The shape to render.</param>
    /// <param name="output">The output to write to.</param>
    /// <param name="next">Renders the shape with its wrappers.</param>
    ValueTask RenderAsync(Shape shape, TextWriter output, ShapeRenderNext next);
}

/// <summary>
/// Continues the rendering of a shape after a <see cref="IShapeRenderFilter"/>.
/// </summary>
public readonly struct ShapeRenderNext
{
    private readonly ShapeRenderer _renderer;
    private readonly int _index;

    internal ShapeRenderNext(ShapeRenderer renderer, int index)
    {
        _renderer = renderer;
        _index = index;
    }

    /// <summary>
    /// Renders the shape to an output, which can be another one than the one given to the filter.
    /// </summary>
    public ValueTask RenderAsync(Shape shape, TextWriter output) => _renderer.RenderFilterAsync(shape, output, _index);
}
