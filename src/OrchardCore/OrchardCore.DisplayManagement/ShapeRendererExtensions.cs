using System.Text.Encodings.Web;

namespace OrchardCore.DisplayManagement;

public static class ShapeRendererExtensions
{
    /// <summary>
    /// Renders a shape to a string, for instance to return the HTML of a shape from an endpoint or to send it in an
    /// email.
    /// </summary>
    /// <param name="renderer">The shape renderer.</param>
    /// <param name="shape">The shape to render. The result is empty when it is <see langword="null"/>.</param>
    /// <param name="htmlEncoder">The encoder of the text of the shape, or <see langword="null"/> to use the default one.</param>
    public static async Task<string> RenderToStringAsync(this IShapeRenderer renderer, Shape shape, HtmlEncoder htmlEncoder = null)
    {
        ArgumentNullException.ThrowIfNull(renderer);

        var content = await renderer.CaptureAsync(shape);

        using var writer = new StringWriter();
        content.WriteTo(writer, htmlEncoder ?? HtmlEncoder.Default);

        return writer.ToString();
    }
}
