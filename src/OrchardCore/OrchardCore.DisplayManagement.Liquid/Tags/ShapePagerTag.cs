using System.Text.Encodings.Web;
using System.Text.Json;
using Fluid;
using Fluid.Ast;
using Fluid.Values;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.Mvc.Utilities;

namespace OrchardCore.DisplayManagement.Liquid.Tags;

public class ShapePagerTag
{
    private static readonly HashSet<string> s_properties =
    [
        "Id",
        "PreviousText",
        "NextText",
        "PreviousClass",
        "NextClass",
        "TagName",
        "ItemTagName",
    ];

    public static async ValueTask<Completion> WriteToAsync((Expression first, IReadOnlyList<FilterArgument> second) arguments, IFluidOutput _1, TextEncoder _2, TemplateContext context)
    {
        var objectValue = (await arguments.first.EvaluateAsync(context)).ToObjectValue(context) as dynamic;

        if (objectValue is Shape shape)
        {
            if (shape.Metadata.Type == "PagerSlim")
            {
                foreach (var argument in arguments.second)
                {
                    var propertyName = argument.Name.ToPascalCaseUnderscore();

                    if (s_properties.Contains(propertyName))
                    {
                        objectValue[propertyName] = (await argument.Expression.EvaluateAsync(context)).ToStringValue(context);
                    }
                }
            }

            var expressions = new NamedExpressionList(arguments.second);

            if (shape.Metadata.Type == "PagerSlim" || shape.Metadata.Type == "Pager")
            {
                if (expressions.HasNamed("item_classes"))
                {
                    var itemClasses = await expressions["item_classes"].EvaluateAsync(context);

                    if (itemClasses.Type == FluidValues.String)
                    {
                        var values = itemClasses.ToStringValue(context).Split(' ', StringSplitOptions.RemoveEmptyEntries);

                        foreach (var value in values)
                        {
                            objectValue.ItemClasses.Add(value);
                        }
                    }
                    else if (itemClasses.Type == FluidValues.Array)
                    {
                        await foreach (var value in itemClasses.EnumerateAsync(context))
                        {
                            objectValue.ItemClasses.Add(value.ToStringValue(context));
                        }
                    }
                }

                if (expressions.HasNamed("classes"))
                {
                    var classes = await expressions["classes"].EvaluateAsync(context);

                    if (classes.Type == FluidValues.String)
                    {
                        var values = classes.ToStringValue(context).Split(' ', StringSplitOptions.RemoveEmptyEntries);

                        foreach (var value in values)
                        {
                            objectValue.Classes.Add(value);
                        }
                    }
                    else if (classes.Type == FluidValues.Array)
                    {
                        await foreach (var value in classes.EnumerateAsync(context))
                        {
                            objectValue.Classes.Add(value.ToStringValue(context));
                        }
                    }
                }

                if (expressions.HasNamed("attributes"))
                {
                    var attributes = await expressions["attributes"].EvaluateAsync(context);

                    if (attributes.Type == FluidValues.String)
                    {
                        var values = JConvert.DeserializeObject<Dictionary<string, string>>(attributes.ToStringValue(context));
                        foreach (var value in values)
                        {
                            objectValue.Attributes.TryAdd(value.Key, value.Value);
                        }
                    }
                }

                if (expressions.HasNamed("item_attributes"))
                {
                    var itemAttributes = await expressions["item_attributes"].EvaluateAsync(context);

                    if (itemAttributes.Type == FluidValues.String)
                    {
                        var values = JConvert.DeserializeObject<Dictionary<string, string>>(itemAttributes.ToStringValue(context));
                        foreach (var value in values)
                        {
                            objectValue.ItemAttributes.TryAdd(value.Key, value.Value);
                        }
                    }
                }
            }
        }

        return Completion.Normal;
    }
}
