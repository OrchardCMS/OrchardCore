using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;

namespace OrchardCore.DisplayManagement.Liquid.Tags;

public class ShapeTabTag
{
    public static async ValueTask<Completion> WriteToAsync(ValueTuple<Expression, Expression> arguments, IFluidOutput _1, TextEncoder _2, TemplateContext context)
    {
        var objectValue = (await arguments.Item1.EvaluateAsync(context)).ToObjectValue(context);

        if (objectValue is Shape shape)
        {
            var shapeTab = (await arguments.Item2.EvaluateAsync(context)).ToStringValue(context);
            shape.Tab = shapeTab;
        }

        return Completion.Normal;
    }
}
