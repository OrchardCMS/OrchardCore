using Fluid;
using Fluid.Values;
using OrchardCore.Liquid;
using OrchardCore.Mvc.Utilities;

namespace OrchardCore.DisplayManagement.Liquid.Filters;

public class NewShapeFilter : ILiquidFilter
{
    public ValueTask<FluidValue> ProcessAsync(FluidValue input, FilterArguments arguments, LiquidTemplateContext ctx)
    {
        var shapeArguments = new ShapeArguments();

        foreach (var name in arguments.Names)
        {
            shapeArguments[name.ToPascalCaseUnderscore()] = arguments[name].ToObjectValue(ctx);
        }

        return ValueTask.FromResult<FluidValue>(ObjectValue.Create(new Shape(input.ToStringValue(ctx), shapeArguments)));
    }
}
