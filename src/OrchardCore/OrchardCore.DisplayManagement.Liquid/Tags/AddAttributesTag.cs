using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;

namespace OrchardCore.DisplayManagement.Liquid.Tags;

public class AddAttributesTag
{
    public static async ValueTask<Completion> WriteToAsync((Expression First, IReadOnlyList<FilterArgument> Second) arguments, IFluidOutput _1, TextEncoder _2, TemplateContext context)
    {
        var objectValue = (await arguments.First.EvaluateAsync(context)).ToObjectValue(context);

        if (objectValue is IShape shape)
        {
            var attributes = arguments.Second;

            foreach (var attribute in attributes)
            {
                shape.Attributes[attribute.Name.Replace('_', '-')] = (await attribute.Expression.EvaluateAsync(context)).ToStringValue(context);
            }
        }

        return Completion.Normal;
    }
}
