using Microsoft.AspNetCore.Razor.TagHelpers;

namespace OrchardCore.DisplayManagement.TagHelpers;

[HtmlTargetElement(TagName, TagStructure = TagStructure.NormalOrSelfClosing)]
public class ShapeMetadataTagHelper : TagHelper
{
    internal const string TagName = "metadata";

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var shape = (Shape)context.Items[typeof(Shape)];

        if (shape != null && output.Attributes.ContainsName("display-type"))
        {
            shape.DisplayType = Convert.ToString(output.Attributes["display-type"].Value);
        }

        await output.GetChildContentAsync();
        output.SuppressOutput();
    }
}
