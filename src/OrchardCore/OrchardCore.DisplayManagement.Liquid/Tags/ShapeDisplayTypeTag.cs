using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;

namespace OrchardCore.DisplayManagement.Liquid.Tags;

public class ShapeDisplayTypeTag
{
    public static async ValueTask<Completion> WriteToAsync((Expression first, Expression second) arguments, IFluidOutput _1, TextEncoder _2, TemplateContext context)
    {
        var objectValue = (await arguments.first.EvaluateAsync(context)).ToObjectValue(context);

        if (objectValue is IShape shape)
        {
            var shapeDisplayType = (await arguments.second.EvaluateAsync(context)).ToStringValue(context);
            shape.Metadata.DisplayType = shapeDisplayType;
        }

        return Completion.Normal;
    }
}
