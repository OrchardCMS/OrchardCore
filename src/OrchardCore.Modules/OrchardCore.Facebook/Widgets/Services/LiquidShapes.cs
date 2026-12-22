using System.Text.Encodings.Web;
using Fluid.Values;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.Facebook.Widgets.ViewModels;
using OrchardCore.Liquid;

namespace OrchardCore.Facebook.Widgets.Services;

public class LiquidShapes(HtmlEncoder htmlEncoder) : ShapeTableProvider
{
    private readonly HtmlEncoder _htmlEncoder = htmlEncoder;

    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("FacebookPluginPart").OnDisplaying(BuildViewModelAsync);
        builder.Describe("FacebookPluginPart_Summary").OnDisplaying(BuildViewModelAsync);

        return ValueTask.CompletedTask;
    }

    private async ValueTask BuildViewModelAsync(ShapeDisplayContext context)
    {
        var model = context.Shape.GetModel<FacebookPluginPartViewModel>();
        var liquidTemplateManager = context.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();

        model.Html = await liquidTemplateManager.RenderStringAsync(model.FacebookPluginPart.Liquid, _htmlEncoder, context.Shape,
            new Dictionary<string, FluidValue>() { ["ContentItem"] = ObjectValue.Create(model.ContentItem) });
    }
}
