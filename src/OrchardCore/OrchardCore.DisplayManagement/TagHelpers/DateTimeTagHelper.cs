using Microsoft.AspNetCore.Razor.TagHelpers;
using OrchardCore.DisplayManagement.ViewModels;

namespace OrchardCore.DisplayManagement.TagHelpers;

[HtmlTargetElement("datetime")]
public class DateTimeTagHelper : TagHelper
{
    private const string UtcAttribute = "utc";
    private const string FormatAttribute = "format";

    private readonly IShapeRenderer _shapeRenderer;

    public DateTimeTagHelper(IShapeRenderer shapeRenderer)
    {
        _shapeRenderer = shapeRenderer;
    }

    [HtmlAttributeName(UtcAttribute)]
    public DateTime? Utc { set; get; }

    [HtmlAttributeName(FormatAttribute)]
    public string Format { set; get; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var shape = new Shape("DateTime", new DateTimeViewModel { Utc = Utc, Format = Format });

        output.Content.SetHtmlContent(await _shapeRenderer.CaptureAsync(shape));

        // We don't want any encapsulating tag around the shape
        output.TagName = null;
    }
}
