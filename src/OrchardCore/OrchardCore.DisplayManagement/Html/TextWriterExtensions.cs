using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace OrchardCore.DisplayManagement.Html;

internal static class TextWriterExtensions
{
    // The type is internal.
    private static readonly Type s_viewBufferTextWriterType =
        typeof(ViewDataDictionary).Assembly.GetType("Microsoft.AspNetCore.Mvc.ViewFeatures.Buffers.ViewBufferTextWriter");

    /// <summary>
    /// Writes some HTML to an output.
    /// </summary>
    /// <remarks>
    /// The output of a Razor page keeps the content until the page is sent, instead of copying its strings, as it does
    /// for the content that the page writes itself. The other ones are written to immediately.
    /// </remarks>
    public static void WriteHtml(this TextWriter output, IHtmlContent content, HtmlEncoder htmlEncoder)
    {
        if (output.GetType() == s_viewBufferTextWriterType)
        {
            output.Write((object)content);
        }
        else
        {
            content.WriteTo(output, htmlEncoder);
        }
    }
}
