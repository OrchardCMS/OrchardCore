using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;
using Fluid.Values;

namespace OrchardCore.DisplayManagement.Liquid.Tags;

public class AddAlternatesTag
{
    public static async ValueTask<Completion> WriteToAsync((Expression First, Expression Second) arguments, IFluidOutput _1, TextEncoder _2, TemplateContext context)
    {
        var objectValue = (await arguments.First.EvaluateAsync(context)).ToObjectValue(context);

        if (objectValue is IShape shape)
        {
            var alternates = await arguments.Second.EvaluateAsync(context);

            if (alternates.Type == FluidValues.String)
            {
                var values = alternates.ToStringValue(context).Split(' ', StringSplitOptions.RemoveEmptyEntries);

                foreach (var value in values)
                {
                    shape.Metadata.Alternates.Add(value);
                }
            }
            else if (alternates.Type == FluidValues.Array)
            {
                await foreach (var value in alternates.EnumerateAsync(context))
                {
                    shape.Metadata.Alternates.Add(value.ToStringValue(context));
                }
            }
        }

        return Completion.Normal;
    }
}
