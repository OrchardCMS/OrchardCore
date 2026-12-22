using System.Text.Encodings.Web;
using Fluid.Values;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.ContentManagement;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.Liquid.ViewModels;
using OrchardCore.Modules;

namespace OrchardCore.Liquid.Services;

[RequireFeatures("OrchardCore.Contents")]
public class LiquidShapes(HtmlEncoder htmlEncoder) : ShapeTableProvider
{
    private readonly HtmlEncoder _htmlEncoder = htmlEncoder;

    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("LiquidPart").OnDisplaying(BuildViewModelAsync);
        builder.Describe("LiquidPart_Summary").OnDisplaying(BuildViewModelAsync);
        builder.Describe("LiquidField").OnDisplaying(BuildViewModelAsync);

        return ValueTask.CompletedTask;
    }

    private async ValueTask BuildViewModelAsync(ShapeDisplayContext context)
    {
        switch (context.Shape.Model)
        {
            case LiquidPartViewModel { LiquidPart: not null } partModel:
                partModel.Html = await RenderAsync(context, partModel.LiquidPart.Liquid, partModel.ContentItem);
                break;

            case LiquidFieldViewModel { Field: not null } fieldModel:
                fieldModel.Html = await RenderAsync(context, fieldModel.Field.Liquid, fieldModel.ContentItem);
                break;
        }
    }

    private Task<string> RenderAsync(ShapeDisplayContext context, string liquid, ContentItem contentItem)
        => context.ServiceProvider.GetRequiredService<ILiquidTemplateManager>().RenderStringAsync(
            liquid,
            _htmlEncoder,
            context.Shape,
            new Dictionary<string, FluidValue>()
            {
                ["ContentItem"] = ObjectValue.Create(contentItem),
            });
}
