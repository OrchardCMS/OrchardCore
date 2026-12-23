using Microsoft.AspNetCore.Razor.TagHelpers;
using OrchardCore.DisplayManagement.ViewModels;

namespace OrchardCore.DisplayManagement.TagHelpers;

[HtmlTargetElement("timespan")]
public class TimeSpanTagHelper : TagHelper
{
    private const string UtcAttribute = "utc";
    private const string OriginAttribute = "origin";

    private readonly IShapeRenderer _shapeRenderer;

    public TimeSpanTagHelper(IShapeRenderer shapeRenderer)
    {
        _shapeRenderer = shapeRenderer;
    }

    [HtmlAttributeName(UtcAttribute)]
    public DateTime? Utc { set; get; }

    [HtmlAttributeName(OriginAttribute)]
    public DateTime? Origin { set; get; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var shape = new Shape("TimeSpan", new TimeSpanViewModel { Utc = Utc, Origin = Origin });

        output.Content.SetHtmlContent(await _shapeRenderer.CaptureAsync(shape));

        // We don't want any encapsulating tag around the shape
        output.TagName = null;
    }
}
