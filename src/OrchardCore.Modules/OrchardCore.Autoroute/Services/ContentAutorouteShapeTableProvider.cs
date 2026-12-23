using OrchardCore.Autoroute.Models;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display;
using OrchardCore.DisplayManagement.Descriptors;

namespace OrchardCore.Autoroute.Services;

public sealed class ContentAutorouteShapeTableProvider : ShapeTableProvider
{
    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("Content")
            .OnDisplaying(context =>
            {
                var shape = context.Shape;

                if (shape.GetContentItem()?.TryGet<AutoroutePart>(out var autoroutePart) == true)
                {
                    shape.AddAlternates(AutorouteAlternatesFactory.GetAlternates(autoroutePart.Path, shape.DisplayType));
                }
            });

        return ValueTask.CompletedTask;
    }
}
