using Microsoft.AspNetCore.Razor.TagHelpers;

namespace OrchardCore.DisplayManagement.TagHelpers;

[HtmlTargetElement("clear-classes", TagStructure = TagStructure.WithoutEndTag)]
public class ClearClassesTagHelper : TagHelper
{
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var shape = (Shape)context.Items[typeof(Shape)];

        shape?.Classes.Clear();

        output.SuppressOutput();

        return Task.CompletedTask;
    }
}
