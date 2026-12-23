using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;

namespace OrchardCore.DisplayManagement.Liquid.Tags;

public class ShapeCacheTag
{
    private static readonly char[] s_separators = [',', ' '];

    public static async ValueTask<Completion> WriteToAsync(ValueTuple<Expression, IReadOnlyList<FilterArgument>> arguments, IFluidOutput _1, TextEncoder _2, TemplateContext context)
    {
        var objectValue = (await arguments.Item1.EvaluateAsync(context)).ToObjectValue(context);

        if (objectValue is Shape shape)
        {
            var expressions = new NamedExpressionList(arguments.Item2);

            if (expressions.HasNamed("cache_id"))
            {
                shape.Cache((await expressions["cache_id"].EvaluateAsync(context)).ToStringValue(context));
            }

            // The other arguments change the settings of a shape that is already cached.
            if (shape.CacheContext is not { } cache)
            {
                return Completion.Normal;
            }

            if (expressions.HasNamed("cache_context"))
            {
                var contexts = (await expressions["cache_context"].EvaluateAsync(context)).ToStringValue(context).Split(s_separators, StringSplitOptions.RemoveEmptyEntries);
                cache.AddContext(contexts);
            }

            if (expressions.HasNamed("cache_tag"))
            {
                var tags = (await expressions["cache_tag"].EvaluateAsync(context)).ToStringValue(context).Split(s_separators, StringSplitOptions.RemoveEmptyEntries);
                cache.AddTag(tags);
            }

            if (expressions.HasNamed("cache_fixed_duration"))
            {
                if (TimeSpan.TryParse((await expressions["cache_fixed_duration"].EvaluateAsync(context)).ToStringValue(context), out var timespan))
                {
                    cache.WithExpiryAfter(timespan);
                }
            }

            if (expressions.HasNamed("cache_sliding_duration"))
            {
                if (TimeSpan.TryParse((await expressions["cache_sliding_duration"].EvaluateAsync(context)).ToStringValue(context), out var timespan))
                {
                    cache.WithExpirySliding(timespan);
                }
            }
        }

        return Completion.Normal;
    }
}
