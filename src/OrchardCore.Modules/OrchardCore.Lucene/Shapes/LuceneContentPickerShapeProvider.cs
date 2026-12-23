using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;

namespace OrchardCore.Lucene;

public sealed class LuceneContentPickerShapeProvider : IShapeAttributeProvider
{
    internal readonly IStringLocalizer S;

    public LuceneContentPickerShapeProvider(IStringLocalizer<LuceneContentPickerShapeProvider> stringLocalizer)
    {
        S = stringLocalizer;
    }

    [Shape]
#pragma warning disable CA1707 // Remove the underscores from member name
    public ValueTask ContentPickerField_Option__Lucene(ShapeRenderContext context)
#pragma warning restore CA1707
    {
        // The model is the selected editor.
        var option = new TagBuilder("option");
        option.MergeAttribute("value", "Lucene");

        if (context.GetModel<string>() == "Lucene")
        {
            option.MergeAttribute("selected", "selected");
        }

        option.InnerHtml.Append(S["Lucene"]);
        context.Write(option);

        return ValueTask.CompletedTask;
    }
}
