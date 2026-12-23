using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;
using OrchardCore.Mvc.Utilities;

namespace OrchardCore.DisplayManagement.Liquid.Tags;

public class ShapeRemovePropertyTag
{
    public static async ValueTask<Completion> WriteToAsync(ValueTuple<Expression, Expression> arguments, IFluidOutput _1, TextEncoder _2, TemplateContext context)
    {
        var objectValue = (await arguments.Item1.EvaluateAsync(context)).ToObjectValue(context);

        if (objectValue is Shape shape)
        {
            var propName = (await arguments.Item2.EvaluateAsync(context)).ToStringValue(context);

            if (!string.IsNullOrEmpty(propName))
            {
                propName = propName.ToPascalCaseUnderscore();

                if (shape.Arguments?.Remove(propName) != true && shape.Model is not null)
                {
                    shape.SetArgument(propName, null);
                }
            }
        }

        return Completion.Normal;
    }
}
