using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;
using OrchardCore.Mvc.Utilities;

namespace OrchardCore.DisplayManagement.Liquid.Tags;

public class ShapeRemovePropertyTag
{
    public static async ValueTask<Completion> WriteToAsync((Expression First, Expression Second) arguments, IFluidOutput _1, TextEncoder _2, TemplateContext context)
    {
        var objectValue = (await arguments.First.EvaluateAsync(context)).ToObjectValue(context);

        if (objectValue is IShape shape)
        {
            var propName = (await arguments.Second.EvaluateAsync(context)).ToStringValue(context);

            if (!string.IsNullOrEmpty(propName))
            {
                shape.Properties.Remove(propName.ToPascalCaseUnderscore());
            }
        }

        return Completion.Normal;
    }
}
