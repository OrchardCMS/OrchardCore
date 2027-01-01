using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Localization;

namespace OrchardCore.Localization.PortableObject;

/// <summary>
/// A plain text translation, encoded when it's rendered as HTML content.
/// </summary>
/// <remarks>
/// The <see cref="LocalizedHtmlString.Value"/> isn't encoded, as it's used as a string that gets encoded where it's
/// rendered, e.g. in an attribute or in JSON.
/// </remarks>
internal sealed class PlainTextLocalizedHtmlString : LocalizedHtmlString, IHtmlContent
{
    private readonly object[] _arguments;

    public PlainTextLocalizedHtmlString(string name, string value, params object[] arguments)
        : base(name, value, isResourceNotFound: false, arguments)
    {
        _arguments = arguments;
    }

    /// <inheritdoc />
    public new void WriteTo(TextWriter writer, HtmlEncoder encoder)
        => new HtmlFormattableString(HtmlEncoder.Default.Encode(Value), _arguments).WriteTo(writer, encoder);
}
