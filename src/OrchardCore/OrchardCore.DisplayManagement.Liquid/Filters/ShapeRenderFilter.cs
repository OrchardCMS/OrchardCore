using Fluid;
using Fluid.Values;
using Microsoft.AspNetCore.Html;
using OrchardCore.Liquid;

namespace OrchardCore.DisplayManagement.Liquid.Filters;

public class ShapeRenderFilter : ILiquidFilter
{
    private readonly IShapeRenderer _shapeRenderer;

    public ShapeRenderFilter(IShapeRenderer shapeRenderer)
    {
        _shapeRenderer = shapeRenderer;
    }

    public ValueTask<FluidValue> ProcessAsync(FluidValue input, FilterArguments arguments, LiquidTemplateContext ctx)
    {
        static async ValueTask<FluidValue> Awaited(ValueTask<IHtmlContent> task)
        {
            return new HtmlContentValue(await task);
        }

        if (input.ToObjectValue(ctx) is Shape shape)
        {
            var task = _shapeRenderer.CaptureAsync(shape);
            if (!task.IsCompletedSuccessfully)
            {
                return Awaited(task);
            }

            return ValueTask.FromResult<FluidValue>(new HtmlContentValue(task.Result));
        }

        return ValueTask.FromResult<FluidValue>(new HtmlContentValue(HtmlString.Empty));
    }
}
