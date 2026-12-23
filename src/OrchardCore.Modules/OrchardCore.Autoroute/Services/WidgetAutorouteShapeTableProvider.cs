using OrchardCore.Autoroute.Models;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display;
using OrchardCore.DisplayManagement.Descriptors;

namespace OrchardCore.Autoroute.Services;

public sealed class WidgetAutorouteShapeTableProvider : ShapeTableProvider
{
    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("Widget")
            .OnDisplaying(context =>
            {
                var shape = context.Shape;

                if (shape.GetContentItem()?.TryGet<AutoroutePart>(out var autoroutePart) == true)
                {
                    shape.AddAlternates(WidgetAutorouteAlternatesFactory.GetAlternates(autoroutePart.Path, shape.DisplayType));
                }
            });

        return ValueTask.CompletedTask;
    }
}
