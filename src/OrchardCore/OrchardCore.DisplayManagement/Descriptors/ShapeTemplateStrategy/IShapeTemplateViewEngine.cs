namespace OrchardCore.DisplayManagement.Descriptors.ShapeTemplateStrategy;

/// <summary>
/// Renders the shape templates that are files with some extensions.
/// </summary>
public interface IShapeTemplateViewEngine
{
    /// <summary>
    /// The extensions of the template files.
    /// </summary>
    IEnumerable<string> TemplateFileExtensions { get; }

    /// <summary>
    /// Renders a shape with a template.
    /// </summary>
    /// <param name="relativePath">The path of the template.</param>
    /// <param name="context">The rendering of the shape, with the output to write to.</param>
    ValueTask RenderAsync(string relativePath, ShapeRenderContext context);
}
