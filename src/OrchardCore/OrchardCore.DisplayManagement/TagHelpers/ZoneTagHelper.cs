using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Logging;
using OrchardCore.DisplayManagement.Layout;

namespace OrchardCore.DisplayManagement.TagHelpers;

[HtmlTargetElement("zone", Attributes = NameAttribute)]
public class ZoneTagHelper : TagHelper
{
    private const string PositionAttribute = "position";
    private const string NameAttribute = "name";

    private readonly ILayoutAccessor _layoutAccessor;
    private readonly ILogger _logger;

    public ZoneTagHelper(ILayoutAccessor layoutAccessor, ILogger<ZoneTagHelper> logger)
    {
        _layoutAccessor = layoutAccessor;
        _logger = logger;
    }

    [HtmlAttributeName(PositionAttribute)]
    public string Position { get; set; }

    [HtmlAttributeName(NameAttribute)]
    public string Name { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        if (string.IsNullOrEmpty(Name))
        {
            throw new ArgumentException("The name attribute can't be empty");
        }

        var childContent = await output.GetChildContentAsync();
        var zone = _layoutAccessor.Layout.GetOrAddZone(Name);

        if (zone.Content is null)
        {
            zone.Add(childContent, Position);
        }
        else
        {
            _logger.LogWarning("The content of a <zone> tag helper is ignored because the zone '{ZoneName}' is already rendered.", Name);
        }

        // Don't render the zone tag or the inner content
        output.SuppressOutput();
    }
}
