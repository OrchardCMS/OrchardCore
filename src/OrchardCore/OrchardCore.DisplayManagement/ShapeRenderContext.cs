using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using OrchardCore.DisplayManagement.Html;
using OrchardCore.DisplayManagement.Implementation;

namespace OrchardCore.DisplayManagement;

/// <summary>
/// What a template needs to render a shape: the shape, the output to write to, and how to render other shapes.
/// </summary>
public readonly struct ShapeRenderContext
{
    // The template of the shape is rendered at this index, and its wrappers at the ones above.
    internal const int TemplateIndex = -1;

    private readonly ShapeRenderer _renderer;
    private readonly int _index;

    internal ShapeRenderContext(ShapeRenderer renderer, Shape shape, TextWriter output, int index)
    {
        _renderer = renderer;
        _index = index;
        Shape = shape;
        Output = output;
    }

    /// <summary>
    /// The shape to render.
    /// </summary>
    public Shape Shape { get; }

    /// <summary>
    /// The output of the template. What is written to it is not HTML encoded.
    /// </summary>
    public TextWriter Output { get; }

    /// <summary>
    /// The services of the current scope.
    /// </summary>
    public IServiceProvider Services => _renderer.Services;

    /// <summary>
    /// The encoder of the text written to the output.
    /// </summary>
    public HtmlEncoder HtmlEncoder => _renderer.HtmlEncoder;

    /// <summary>
    /// Returns the model of the shape.
    /// </summary>
    /// <typeparam name="TModel">The type of the model.</typeparam>
    public TModel GetModel<TModel>() => Shape.GetModel<TModel>();

    /// <summary>
    /// Renders a shape to the output. Nothing is rendered when it is <see langword="null"/>.
    /// </summary>
    public ValueTask RenderAsync(Shape shape) => _renderer.RenderAsync(shape, Output);

    /// <summary>
    /// Renders the items of the shape to the output.
    /// </summary>
    public ValueTask RenderItemsAsync() => _renderer.RenderItemsAsync(Shape, Output);

    /// <summary>
    /// Renders a zone of the shape to the output. Nothing is rendered when the zone doesn't exist.
    /// </summary>
    public ValueTask RenderZoneAsync(string name) => _renderer.RenderAsync(Shape.GetZone(name), Output);

    /// <summary>
    /// Renders what the template wraps, when it renders a wrapper. Nothing is rendered otherwise.
    /// </summary>
    public ValueTask RenderChildContentAsync()
        => _index == TemplateIndex ? ValueTask.CompletedTask : _renderer.RenderTemplateAsync(Shape, Output, _index - 1);

    /// <summary>
    /// Renders what the template wraps to the <see cref="Shape.ChildContent"/> of the shape, when it renders a
    /// wrapper. It is for the template engines whose templates can only read a value, use
    /// <see cref="RenderChildContentAsync"/> otherwise.
    /// </summary>
    public ValueTask CaptureChildContentAsync()
        => _index == TemplateIndex ? ValueTask.CompletedTask : _renderer.CaptureChildContentAsync(Shape, _index - 1);

    /// <summary>
    /// Renders a shape, without writing it to the output.
    /// </summary>
    public ValueTask<IHtmlContent> CaptureAsync(Shape shape) => _renderer.CaptureAsync(shape);

    /// <summary>
    /// Writes some text to the output, HTML encoded.
    /// </summary>
    public void Write(string text)
    {
        if (!string.IsNullOrEmpty(text))
        {
            HtmlEncoder.Encode(Output, text);
        }
    }

    /// <summary>
    /// Writes some HTML to the output, which can keep a reference to it.
    /// </summary>
    public void Write(IHtmlContent content)
    {
        if (content is not null)
        {
            Output.WriteHtml(content, HtmlEncoder);
        }
    }

    internal ShapeRenderContext WithOutput(TextWriter output) => new(_renderer, Shape, output, _index);
}
