using OrchardCore.Alias.Models;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display;
using OrchardCore.DisplayManagement.Descriptors;

namespace OrchardCore.Alias.Services;

public sealed class WidgetAliasShapeTableProvider : ShapeTableProvider
{
    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("Widget")
            .OnDisplaying(context =>
            {
                var shape = context.Shape;

                if (shape.GetContentItem()?.TryGet<AliasPart>(out var aliasPart) == true)
                {
                    shape.AddAlternates(WidgetAliasAlternatesFactory.GetAlternates(aliasPart.Alias, shape.DisplayType));
                }
            });

        return ValueTask.CompletedTask;
    }
}
