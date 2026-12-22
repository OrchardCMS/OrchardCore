using Microsoft.AspNetCore.Html;
using OrchardCore.Demo.ViewModels;

namespace OrchardCore.DisplayManagement.Descriptors;

public class DemoShapeProvider : ShapeTableProvider, IShapeAttributeProvider
{
    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("Foo")
            .OnDisplaying(context => context.Shape.Content = new HtmlString("<h1>Hi</h1>"));

        return ValueTask.CompletedTask;
    }

    [Shape]
#pragma warning disable CA1822 // Mark members as static
    public ValueTask Baz(ShapeRenderContext context)
#pragma warning restore CA1822 // Mark members as static
    {
        var model = context.GetModel<BazViewModel>();

        for (var i = 0; i < model.Count; i++)
        {
            context.Write(model.Text);
        }

        return ValueTask.CompletedTask;
    }
}
