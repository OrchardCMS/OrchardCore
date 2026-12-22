using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.Modules;

namespace OrchardCore.ContentFields.Media;

[RequireFeatures("OrchardCore.Media")]
public class MediaShapes : ShapeTableProvider
{
    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("HtmlField_Edit")
            .OnDisplaying(displaying =>
            {
                var editor = displaying.Shape;

                if (editor.Type == "HtmlField_Edit__Wysiwyg")
                {
                    editor.AddWrapper("Media_Wrapper__HtmlField");
                }

                if (editor.Type == "HtmlField_Edit__Trumbowyg")
                {
                    editor.AddWrapper("Media_Wrapper__HtmlField");
                }
            });

        return ValueTask.CompletedTask;
    }
}
