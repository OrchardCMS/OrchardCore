using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;
using Fluid.Values;

namespace OrchardCore.DisplayManagement.Liquid.Tags;

public class AddWrappersTag
{
    public static async ValueTask<Completion> WriteToAsync(ValueTuple<Expression, Expression> arguments, IFluidOutput _1, TextEncoder _2, TemplateContext context)
    {
        var objectValue = (await arguments.Item1.EvaluateAsync(context)).ToObjectValue(context);

        if (objectValue is Shape shape)
        {
            var wrappers = (await arguments.Item2.EvaluateAsync(context));

            if (wrappers.Type == FluidValues.String)
            {
                var values = wrappers.ToStringValue(context).Split(' ', StringSplitOptions.RemoveEmptyEntries);

                foreach (var value in values)
                {
                    shape.AddWrapper(value);
                }
            }
            else if (wrappers.Type == FluidValues.Array)
            {
                await foreach (var value in wrappers.EnumerateAsync(context))
                {
                    shape.AddWrapper(value.ToStringValue(context));
                }
            }
        }

        return Completion.Normal;
    }
}
