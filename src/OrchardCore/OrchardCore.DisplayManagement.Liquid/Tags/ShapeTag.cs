using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Liquid;
using OrchardCore.Mvc.Utilities;

namespace OrchardCore.DisplayManagement.Liquid.Tags;

public class ShapeTag
{
    private static readonly char[] s_separators = [',', ' '];

    public static async ValueTask<Completion> WriteToAsync(IReadOnlyList<FilterArgument> argumentsList, IFluidOutput output, TextEncoder _, TemplateContext context)
    {
        var services = ((LiquidTemplateContext)context).Services;
        var shapeRenderer = services.GetRequiredService<IShapeRenderer>();

        string cacheId = null;
        TimeSpan? cacheFixedDuration = null;
        TimeSpan? cacheSlidingDuration = null;
        // string cacheDependency = null;
        string cacheContext = null;
        string cacheTag = null;

        string id = null;
        string alternate = null;
        string wrapper = null;
        string type = null;

        var shapeArguments = new ShapeArguments();

        foreach (var argument in argumentsList)
        {
            switch (argument.Name)
            {
                case "cache_id": cacheId = (await argument.Expression.EvaluateAsync(context)).ToStringValue(context); break;

#pragma warning disable CA1806 // Do not ignore method results
                case "cache_fixed_duration": TimeSpan.TryParse((await argument.Expression.EvaluateAsync(context)).ToStringValue(context), out var fd); cacheFixedDuration = fd; break;
                case "cache_sliding_duration": TimeSpan.TryParse((await argument.Expression.EvaluateAsync(context)).ToStringValue(context), out var sd); cacheSlidingDuration = sd; break;
#pragma warning restore CA1806 // Do not ignore method results

                // case "cache_dependency": cacheDependency = (await argument.Expression.EvaluateAsync(context)).ToStringValue(); break;
                case "cache_context": cacheContext = (await argument.Expression.EvaluateAsync(context)).ToStringValue(context); break;
                case "cache_tag": cacheTag = (await argument.Expression.EvaluateAsync(context)).ToStringValue(context); break;

                case "id": id = (await argument.Expression.EvaluateAsync(context)).ToStringValue(context); break;
                case "alternate": alternate = (await argument.Expression.EvaluateAsync(context)).ToStringValue(context); break;
                case "wrapper": wrapper = (await argument.Expression.EvaluateAsync(context)).ToStringValue(context); break;

                case null:
                case "type":
                case "": type = (await argument.Expression.EvaluateAsync(context)).ToStringValue(context); break;

                default: shapeArguments[argument.Name.ToPascalCaseUnderscore()] = (await argument.Expression.EvaluateAsync(context)).ToObjectValue(context); break;
            }
        }

        var shape = new Shape(type, shapeArguments);

        if (!string.IsNullOrEmpty(id))
        {
            shape.Id = id;
        }

        if (!string.IsNullOrEmpty(alternate))
        {
            shape.AddAlternate(alternate);
        }

        if (!string.IsNullOrEmpty(wrapper))
        {
            shape.AddWrapper(wrapper);
        }

        if (!string.IsNullOrWhiteSpace(cacheId))
        {
            var cache = shape.Cache(cacheId);

            if (cacheFixedDuration.HasValue)
            {
                cache.WithExpiryAfter(cacheFixedDuration.Value);
            }

            if (cacheSlidingDuration.HasValue)
            {
                cache.WithExpirySliding(cacheSlidingDuration.Value);
            }

            if (!string.IsNullOrWhiteSpace(cacheContext))
            {
                var contexts = cacheContext.Split(s_separators, StringSplitOptions.RemoveEmptyEntries);
                cache.AddContext(contexts);
            }

            if (!string.IsNullOrWhiteSpace(cacheTag))
            {
                var tags = cacheTag.Split(s_separators, StringSplitOptions.RemoveEmptyEntries);
                cache.AddTag(tags);
            }
        }

        await shapeRenderer.RenderAsync(shape, output.AsTextWriter());

        return Completion.Normal;
    }
}
