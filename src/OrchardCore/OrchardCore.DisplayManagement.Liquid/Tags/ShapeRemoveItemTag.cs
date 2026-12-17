using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;
using OrchardCore.DisplayManagement.Shapes;

namespace OrchardCore.DisplayManagement.Liquid.Tags;

public class ShapeRemoveItemTag
{
    public static async ValueTask<Completion> WriteToAsync((Expression First, Expression Second) arguments, IFluidOutput _1, TextEncoder _2, TemplateContext context)
    {
        var objectValue = (await arguments.First.EvaluateAsync(context)).ToObjectValue(context);

        if (objectValue is Shape shape && shape.Items != null)
        {
            var shapeName = (await arguments.Second.EvaluateAsync(context)).ToStringValue(context);
            shape.Remove(shapeName);
        }

        return Completion.Normal;
    }
}
