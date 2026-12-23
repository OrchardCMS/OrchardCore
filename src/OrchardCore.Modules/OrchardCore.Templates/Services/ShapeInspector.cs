using OrchardCore.DisplayManagement;
using OrchardCore.Templates.Models;

namespace OrchardCore.Templates.Services;

/// <summary>
/// Records the shapes rendered while it is recording, with their alternates, to show which templates render a content item.
/// It does nothing otherwise.
/// </summary>
public sealed class ShapeInspector : IShapeRenderFilter
{
    private List<InspectedShape> _shapes;
    private int _depth;

    /// <summary>
    /// Starts recording the rendered shapes.
    /// </summary>
    public void Start()
    {
        _shapes = [];
        _depth = 0;
    }

    /// <summary>
    /// Stops recording.
    /// </summary>
    /// <returns>The rendered shapes, in the order they started to render, each one before the shapes it renders.</returns>
    public IReadOnlyList<InspectedShape> Stop()
    {
        var shapes = _shapes ?? [];

        _shapes = null;

        return shapes;
    }

    public ValueTask RenderAsync(Shape shape, TextWriter output, ShapeRenderNext next)
        => _shapes is null ? next.RenderAsync(shape, output) : InspectAsync(shape, output, next);

    private async ValueTask InspectAsync(Shape shape, TextWriter output, ShapeRenderNext next)
    {
        var inspectedShape = new InspectedShape
        {
            Type = shape.Type,
            Differentiator = shape.Differentiator,
            Depth = _depth,
        };

        _shapes.Add(inspectedShape);
        _depth++;

        try
        {
            await next.RenderAsync(shape, output);
        }
        finally
        {
            _depth--;

            // The alternates are complete once the shape is rendered, its displaying handlers adding some of them.
            inspectedShape.Alternates = shape.Alternates.Reverse().ToList();
        }
    }
}
