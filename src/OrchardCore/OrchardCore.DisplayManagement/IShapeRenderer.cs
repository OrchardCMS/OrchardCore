using Microsoft.AspNetCore.Html;

namespace OrchardCore.DisplayManagement;

/// <summary>
/// Renders shapes.
/// </summary>
/// <remarks>
/// Use <see cref="ShapeRendererExtensions.RenderToStringAsync"/> to render a shape to a string outside of a view.
/// </remarks>
public interface IShapeRenderer
{
    /// <summary>
    /// Renders a shape to an output. Nothing is rendered when the shape is <see langword="null"/>.
    /// </summary>
    ValueTask RenderAsync(Shape shape, TextWriter output);

    /// <summary>
    /// Renders a shape to some content, to write it later or to use it as a value.
    /// </summary>
    /// <returns>The content, which is never <see langword="null"/>.</returns>
    ValueTask<IHtmlContent> CaptureAsync(Shape shape);
}
