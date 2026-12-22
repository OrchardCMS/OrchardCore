using Microsoft.AspNetCore.Razor.TagHelpers;

namespace OrchardCore.DisplayManagement.TagHelpers;

[HtmlTargetElement("clear-alternates", ParentTag = ShapeMetadataTagHelper.TagName, TagStructure = TagStructure.WithoutEndTag)]
public class ClearAlternatesTagHelper : TagHelper
{
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var shape = (Shape)context.Items[typeof(Shape)];

        if (shape is not null)
        {
            shape.Alternates = AlternateSet.Empty;
        }

        output.SuppressOutput();

        return Task.CompletedTask;
    }
}
