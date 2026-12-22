using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;

namespace OrchardCore.Elasticsearch;

public class ElasticContentPickerShapeProvider : IShapeAttributeProvider
{
    protected readonly IStringLocalizer S;

    public ElasticContentPickerShapeProvider(IStringLocalizer<ElasticContentPickerShapeProvider> stringLocalizer)
    {
        S = stringLocalizer;
    }

    [Shape]
#pragma warning disable CA1707 // Remove the underscores from member name
    public ValueTask ContentPickerField_Option__Elasticsearch(ShapeRenderContext context)
#pragma warning restore CA1707
    {
        // The model is the selected editor.
        var option = new TagBuilder("option");
        option.MergeAttribute("value", "Elasticsearch");

        if (context.GetModel<string>() == "Elasticsearch")
        {
            option.MergeAttribute("selected", "selected");
        }

        option.InnerHtml.Append(S["Elasticsearch"]);
        context.Write(option);

        return ValueTask.CompletedTask;
    }
}
