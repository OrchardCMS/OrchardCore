using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.Modules;

namespace OrchardCore.Markdown.Media;

[RequireFeatures("OrchardCore.Media")]
public class MediaShapes : ShapeTableProvider
{
    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("MarkdownBodyPart_Edit")
            .OnDisplaying(displaying =>
            {
                var editor = displaying.Shape;

                if (editor.Type == "MarkdownBodyPart_Edit__Wysiwyg")
                {
                    editor.AddWrapper("Media_Wrapper__MarkdownBodyPart");
                }
            });

        builder.Describe("MarkdownField_Edit")
            .OnDisplaying(displaying =>
            {
                var editor = displaying.Shape;

                if (editor.Type == "MarkdownField_Edit__Wysiwyg")
                {
                    editor.AddWrapper("Media_Wrapper__MarkdownBodyPart");
                }
            });

        return ValueTask.CompletedTask;
    }
}
