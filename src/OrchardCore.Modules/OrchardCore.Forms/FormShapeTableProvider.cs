using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Utilities;
using OrchardCore.Forms.Models;

namespace OrchardCore.Forms;

public class FormShapeTableProvider : IShapeTableProvider
{
    public ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("Widget__Form")
            .OnDisplaying(context =>
            {
                if (context.Shape.GetContentItem() is { } contentItem
                    && contentItem.TryGet<FormElementPart>(out var elementPart)
                    && !string.IsNullOrEmpty(elementPart.Id))
                {
                    context.Shape.AddAlternate($"Widget__{contentItem.ContentType}_{elementPart.Id.EncodeAlternateElement()}");
                }
            });

        return ValueTask.CompletedTask;
    }
}
