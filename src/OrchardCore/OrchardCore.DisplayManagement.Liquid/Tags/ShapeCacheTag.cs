using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;

namespace OrchardCore.DisplayManagement.Liquid.Tags;

public class ShapeCacheTag
{
    private static readonly char[] s_separators = [',', ' '];

    public static async ValueTask<Completion> WriteToAsync((Expression first, IReadOnlyList<FilterArgument> second) arguments, IFluidOutput _1, TextEncoder _2, TemplateContext context)
    {
        var objectValue = (await arguments.first.EvaluateAsync(context)).ToObjectValue(context);

        if (objectValue is IShape shape)
        {
            var expressions = new NamedExpressionList(arguments.second);

            var metadata = shape.Metadata;

            if (expressions.HasNamed("cache_id"))
            {
                metadata.Cache((await expressions["cache_id"].EvaluateAsync(context)).ToStringValue(context));
            }

            if (expressions.HasNamed("cache_context"))
            {
                var contexts = (await expressions["cache_context"].EvaluateAsync(context)).ToStringValue(context).Split(s_separators, StringSplitOptions.RemoveEmptyEntries);
                metadata.Cache().AddContext(contexts);
            }

            if (expressions.HasNamed("cache_tag"))
            {
                var tags = (await expressions["cache_tag"].EvaluateAsync(context)).ToStringValue(context).Split(s_separators, StringSplitOptions.RemoveEmptyEntries);
                metadata.Cache().AddTag(tags);
            }

            if (expressions.HasNamed("cache_fixed_duration"))
            {
                if (TimeSpan.TryParse((await expressions["cache_fixed_duration"].EvaluateAsync(context)).ToStringValue(context), out var timespan))
                {
                    metadata.Cache().WithExpiryAfter(timespan);
                }
            }

            if (expressions.HasNamed("cache_sliding_duration"))
            {
                if (TimeSpan.TryParse((await expressions["cache_sliding_duration"].EvaluateAsync(context)).ToStringValue(context), out var timespan))
                {
                    metadata.Cache().WithExpirySliding(timespan);
                }
            }
        }

        return Completion.Normal;
    }
}
