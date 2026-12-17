using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;

namespace OrchardCore.DisplayManagement.Liquid.Tags;

public class ShapeDisplayTypeTag
{
    public static async ValueTask<Completion> WriteToAsync((Expression First, Expression Second) arguments, IFluidOutput _1, TextEncoder _2, TemplateContext context)
    {
        var objectValue = (await arguments.First.EvaluateAsync(context)).ToObjectValue(context);

        if (objectValue is IShape shape)
        {
            var shapeDisplayType = (await arguments.Second.EvaluateAsync(context)).ToStringValue(context);
            shape.Metadata.DisplayType = shapeDisplayType;
        }

        return Completion.Normal;
    }
}
