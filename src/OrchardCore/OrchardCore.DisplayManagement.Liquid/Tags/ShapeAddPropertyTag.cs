using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;
using OrchardCore.Mvc.Utilities;

namespace OrchardCore.DisplayManagement.Liquid.Tags;

public class ShapeAddPropertyTag
{
    public static async ValueTask<Completion> WriteToAsync((Expression First, IReadOnlyList<FilterArgument> Second) arguments, IFluidOutput _1, TextEncoder _2, TemplateContext context)
    {
        var objectValue = (await arguments.First.EvaluateAsync(context)).ToObjectValue(context);

        if (objectValue is IShape shape)
        {
            var attributes = arguments.Second;

            foreach (var property in attributes)
            {
                shape.Properties[property.Name.ToPascalCaseUnderscore()] = (await property.Expression.EvaluateAsync(context)).ToObjectValue(context);
            }
        }

        return Completion.Normal;
    }
}
