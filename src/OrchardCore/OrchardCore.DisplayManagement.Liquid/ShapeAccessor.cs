using Fluid;
using Fluid.Values;
using Microsoft.AspNetCore.Html;

namespace OrchardCore.DisplayManagement.Liquid;

/// <summary>
/// Gets the members of a shape in the Liquid templates.
/// </summary>
/// <remarks>
/// A name is searched in the model of the shape, its arguments, its zones, its own members, then among its items.
/// <c>Metadata</c> only gives the members of the shape, and <c>Value</c> gives its model.
/// </remarks>
internal sealed class ShapeAccessor : MemberAccessor
{
    public override ValueTask<FluidValue> GetAsync(object obj, string name, TemplateContext context)
    {
        var shape = (Shape)obj;

        if (name == "Metadata")
        {
            return ValueTask.FromResult<FluidValue>(ObjectValue.Create(new ShapeMetadata(shape)));
        }

        if (shape.Model is { } model and not ShapeArguments &&
            context.Options.MemberAccessStrategy.GetAccessor(model.GetType(), name, context.Options.ModelNamesComparer) is { } accessor)
        {
            var task = accessor.GetAsync(model, name, context);

            if (!task.IsCompletedSuccessfully)
            {
                return AwaitedAsync(task, shape, name, context);
            }

            if (task.Result is { } value && !value.IsNil())
            {
                return ValueTask.FromResult(value);
            }
        }

        return ValueTask.FromResult(GetShapeMember(shape, name, context));

        static async ValueTask<FluidValue> AwaitedAsync(ValueTask<FluidValue> task, Shape shape, string name, TemplateContext context)
        {
            var value = await task;

            return value.IsNil() ? GetShapeMember(shape, name, context) : value;
        }
    }

    private static FluidValue GetShapeMember(Shape shape, string name, TemplateContext context)
    {
        if (shape.Arguments is { } arguments && arguments.TryGetValue(name, out var argument) && argument is not null)
        {
            return FluidValue.Create(argument, context.Options);
        }

        if (shape.HasZone(name))
        {
            return ObjectValue.Create(shape.GetZone(name));
        }

        object value = name switch
        {
            "Id" => shape.Id,
            "TagName" => shape.TagName,
            "Classes" => shape.Classes,
            "Attributes" => shape.Attributes,
            "Items" => shape.Items,
            "HasItems" => shape.HasItems,
            "Properties" => shape.Arguments,
            "Value" => shape.Model,
            // 'MyNamedPart', 'MyType__MyField' or 'MyType-MyField'.
            _ => shape.GetItem(name) ?? GetItemByNormalizedName(shape, name.Replace("__", "-")),
        };

        return FluidValue.Create(value, context.Options);
    }

    private static Shape GetItemByNormalizedName(Shape shape, string name)
    {
        foreach (var item in shape.Items)
        {
            if (item.Name is { } itemName && itemName.Replace("__", "-") == name)
            {
                return item;
            }
        }

        return null;
    }

    /// <summary>
    /// The members of a shape that aren't the ones of its model.
    /// </summary>
    private sealed class ShapeMetadata
    {
        private readonly Shape _shape;

        public ShapeMetadata(Shape shape)
        {
            _shape = shape;
        }

        public string Type => _shape.Type;

        public string Name => _shape.Name;

        public string DisplayType => _shape.DisplayType;

        public string Differentiator => _shape.Differentiator;

        public string Prefix => _shape.Prefix;

        public string Position => _shape.Position;

        public string PlacementSource => _shape.PlacementSource;

        public string Tab => _shape.Tab.Name;

        public string Card => _shape.Card.Name;

        public string Column => _shape.Column.Name;

        public IReadOnlyList<string> Alternates => _shape.Alternates;

        public IReadOnlyList<string> Wrappers => _shape.Wrappers;

        public IHtmlContent ChildContent => _shape.ChildContent;
    }
}
