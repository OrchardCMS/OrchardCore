using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.Modules;

namespace OrchardCore.Html.Media;

[RequireFeatures("OrchardCore.Media")]
public class MediaShapes : ShapeTableProvider
{
    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("HtmlBodyPart_Edit")
            .OnDisplaying(displaying =>
            {
                var editor = displaying.Shape;

                if (editor.Type == "HtmlBodyPart_Edit__Wysiwyg")
                {
                    editor.AddWrapper("Media_Wrapper__HtmlBodyPart");
                }

                if (editor.Type == "HtmlBodyPart_Edit__Trumbowyg")
                {
                    editor.AddWrapper("Media_Wrapper__HtmlBodyPart");
                }
            });

        return ValueTask.CompletedTask;
    }
}
