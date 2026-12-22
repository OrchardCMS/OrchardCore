using Microsoft.AspNetCore.Razor.TagHelpers;

namespace OrchardCore.DisplayManagement.TagHelpers;

[HtmlTargetElement("remove-alternate", ParentTag = ShapeMetadataTagHelper.TagName, Attributes = "name", TagStructure = TagStructure.WithoutEndTag)]
public class RemoveAlternateTagHelper : TagHelper
{
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var shape = (Shape)context.Items[typeof(Shape)];

        if (shape is not null)
        {
            shape.Alternates = shape.Alternates.Remove(Convert.ToString(output.Attributes["name"].Value));
        }

        output.SuppressOutput();

        return Task.CompletedTask;
    }
}
