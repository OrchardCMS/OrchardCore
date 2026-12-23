using Cysharp.Text;
using Fluid;
using Fluid.Values;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Razor.TagHelpers;
using OrchardCore.Liquid;

namespace OrchardCore.DisplayManagement.Liquid.Filters;

public class ShapeStringifyFilter : ILiquidFilter
{
    private readonly IShapeRenderer _shapeRenderer;

    public ShapeStringifyFilter(IShapeRenderer shapeRenderer)
    {
        _shapeRenderer = shapeRenderer;
    }

    public ValueTask<FluidValue> ProcessAsync(FluidValue input, FilterArguments arguments, LiquidTemplateContext ctx)
    {
        static async ValueTask<FluidValue> Awaited(ValueTask<IHtmlContent> task)
        {
            using var writer = new ZStringWriter();
            (await task).WriteTo(writer, NullHtmlEncoder.Default);
            return StringValue.Create(writer.ToString(), encode: false);
        }

        if (input.ToObjectValue(ctx) is Shape shape)
        {
            var task = _shapeRenderer.CaptureAsync(shape);
            if (!task.IsCompletedSuccessfully)
            {
                return Awaited(task);
            }

            using var writer = new ZStringWriter();
            task.Result.WriteTo(writer, NullHtmlEncoder.Default);
            return ValueTask.FromResult<FluidValue>(StringValue.Create(writer.ToString(), encode: false));
        }

        return ValueTask.FromResult<FluidValue>(StringValue.Empty);
    }
}
