using System.Text.Encodings.Web;
using System.Text.Json;
using Fluid;
using Fluid.Ast;
using Fluid.Values;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.DisplayManagement.ViewModels;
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

    public static async ValueTask<Completion> WriteToAsync(ValueTuple<Expression, IReadOnlyList<FilterArgument>> arguments, IFluidOutput _1, TextEncoder _2, TemplateContext context)
    {
        var objectValue = (await arguments.Item1.EvaluateAsync(context)).ToObjectValue(context);

        if (objectValue is Shape shape)
        {
            if (shape.Type == "PagerSlim")
            {
                foreach (var argument in arguments.Item2)
                {
                    var propertyName = argument.Name.ToPascalCaseUnderscore();

                    if (s_properties.Contains(propertyName))
                    {
                        var value = (await argument.Expression.EvaluateAsync(context)).ToStringValue(context);

                        switch (propertyName)
                        {
                            case nameof(Shape.Id): shape.Id = value; break;
                            case nameof(Shape.TagName): shape.TagName = value; break;
                            default: shape.SetArgument(propertyName, value); break;
                        }
                    }
                }
            }

            var expressions = new NamedExpressionList(arguments.Item2);

            if (shape.Type == "PagerSlim" || shape.Type == "Pager")
            {
                var list = shape.GetModel<ListViewModel>();

                if (expressions.HasNamed("item_classes"))
                {
                    var itemClasses = await expressions["item_classes"].EvaluateAsync(context);

                    if (itemClasses.Type == FluidValues.String)
                    {
                        var values = itemClasses.ToStringValue(context).Split(' ', StringSplitOptions.RemoveEmptyEntries);

                        foreach (var value in values)
                        {
                            list.ItemClasses.Add(value);
                        }
                    }
                    else if (itemClasses.Type == FluidValues.Array)
                    {
                        await foreach (var value in itemClasses.EnumerateAsync(context))
                        {
                            list.ItemClasses.Add(value.ToStringValue(context));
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
                            shape.Classes.Add(value);
                        }
                    }
                    else if (classes.Type == FluidValues.Array)
                    {
                        await foreach (var value in classes.EnumerateAsync(context))
                        {
                            shape.Classes.Add(value.ToStringValue(context));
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
                            shape.Attributes.TryAdd(value.Key, value.Value);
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
                            list.ItemAttributes.TryAdd(value.Key, value.Value);
                        }
                    }
                }
            }
        }

        return Completion.Normal;
    }
}
