using OrchardCore.Alias.Models;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display;
using OrchardCore.DisplayManagement.Descriptors;

namespace OrchardCore.Alias.Services;

public sealed class ContentAliasShapeTableProvider : ShapeTableProvider
{
    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("Content")
            .OnDisplaying(context =>
            {
                var shape = context.Shape;

                if (shape.GetContentItem()?.TryGet<AliasPart>(out var aliasPart) == true)
                {
                    shape.AddAlternates(AliasAlternatesFactory.GetAlternates(aliasPart.Alias, shape.DisplayType));
                }
            });

        return ValueTask.CompletedTask;
    }
}
