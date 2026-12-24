using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Shapes;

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
    public IHtmlContent ContentPickerField_Option__Lucene(dynamic shape)
#pragma warning restore CA1707
    {
        var selected = shape.Editor == "Lucene";
        if (selected)
        {
            return new HtmlFormattableString("<option value=\"Lucene\" selected=\"selected\">{0}</option>", S["Lucene"]);
        }
        return new HtmlFormattableString("<option value=\"Lucene\">{0}</option>", S["Lucene"]);
    }
}
