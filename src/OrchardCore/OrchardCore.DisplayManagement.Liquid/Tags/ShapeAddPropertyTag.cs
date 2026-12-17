using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;
using OrchardCore.Mvc.Utilities;

namespace OrchardCore.DisplayManagement.Liquid.Tags;

public class ShapeAddPropertyTag
{
    public static async ValueTask<Completion> WriteToAsync((Expression first, IReadOnlyList<FilterArgument> second) arguments, IFluidOutput _1, TextEncoder _2, TemplateContext context)
    {
        var objectValue = (await arguments.first.EvaluateAsync(context)).ToObjectValue(context);

        if (objectValue is IShape shape)
        {
            var attributes = arguments.second;

            foreach (var property in attributes)
            {
                shape.Properties[property.Name.ToPascalCaseUnderscore()] = (await property.Expression.EvaluateAsync(context)).ToObjectValue(context);
            }
        }

        return Completion.Normal;
    }
}
