using Microsoft.AspNetCore.Razor.TagHelpers;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.TagHelpers;

namespace OrchardCore.Demo.TagHelpers;

[HtmlTargetElement("baz")]
public class BazTagHelper : BaseShapeTagHelper
{
    public BazTagHelper(IShapeRenderer shapeRenderer)
        : base(shapeRenderer)
    {
        Type = "Baz";
    }
}
