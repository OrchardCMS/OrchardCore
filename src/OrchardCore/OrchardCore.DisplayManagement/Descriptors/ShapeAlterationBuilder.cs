using OrchardCore.Environment.Extensions.Features;

namespace OrchardCore.DisplayManagement.Descriptors;

public class ShapeAlterationBuilder
{
    private IFeatureInfo _feature;
    private readonly string _shapeType;
    private readonly string _bindingName;
    private readonly List<Action<ShapeDescriptor>> _configurations = [];

    public ShapeAlterationBuilder(IFeatureInfo feature, string shapeType)
    {
        _feature = feature;
        _bindingName = shapeType;
        var delimiterIndex = shapeType.IndexOf("__", StringComparison.Ordinal);

        if (delimiterIndex < 0)
        {
            _shapeType = shapeType;
        }
        else
        {
            _shapeType = shapeType[..delimiterIndex];
        }
    }

    public ShapeAlterationBuilder From(IFeatureInfo feature)
    {
        _feature = feature;
        return this;
    }

    public ShapeAlterationBuilder Configure(Action<ShapeDescriptor> action)
    {
        _configurations.Add(action);
        return this;
    }

    /// <summary>
    /// Sets the template of the shape type or alternate that is described.
    /// </summary>
    /// <param name="bindingSource">Where the template comes from, for diagnostics.</param>
    /// <param name="renderAsync">Renders a shape.</param>
    public ShapeAlterationBuilder BoundAs(string bindingSource, Func<ShapeRenderContext, ValueTask> renderAsync)
    {
        ArgumentException.ThrowIfNullOrEmpty(bindingSource);

        // Schedule the configuration.
        return Configure(descriptor =>
        {
            var binding = new ShapeBinding
            {
                BindingName = _bindingName,
                BindingSource = bindingSource,
                RenderAsync = renderAsync,
            };

            // ShapeDescriptor.Bindings is a case insensitive dictionary.
            descriptor.Bindings[_bindingName] = binding;
        });
    }

    /// <summary>
    /// Called when a shape is about to be rendered, before its template is selected, for instance to add alternates or
    /// to load the data its template needs. It runs once for a shape, and doesn't run when the rendered shape is found
    /// in the cache.
    /// </summary>
    public ShapeAlterationBuilder OnDisplaying(Action<ShapeDisplayContext> action)
    {
        return OnDisplaying(ctx =>
        {
            action(ctx);

            return ValueTask.CompletedTask;
        });
    }

    /// <inheritdoc cref="OnDisplaying(Action{ShapeDisplayContext})" />
    public ShapeAlterationBuilder OnDisplaying(Func<ShapeDisplayContext, ValueTask> actionAsync)
    {
        return Configure(descriptor =>
        {
            descriptor.Displaying = [.. descriptor.Displaying, actionAsync];
        });
    }

    /// <summary>
    /// Renders another shape type around the shapes of this type.
    /// </summary>
    public ShapeAlterationBuilder Wrapper(string shapeType)
    {
        return Configure(descriptor =>
        {
            descriptor.Wrappers = descriptor.Wrappers.Add(shapeType);
        });
    }

    public ShapeAlterationBuilder Placement(Func<ShapePlacementContext, PlacementInfo> action)
    {
        return Configure(descriptor =>
        {
            var next = descriptor.Placement;
            descriptor.Placement = ctx => action(ctx) ?? next(ctx);
        });
    }

    public ShapeAlterationBuilder Placement(Func<ShapePlacementContext, bool> predicate, PlacementInfo location)
    {
        return Configure(descriptor =>
        {
            var next = descriptor.Placement;
            descriptor.Placement = ctx => predicate(ctx) ? location : next(ctx);
        });
    }

    public ShapeAlteration Build()
    {
        return new ShapeAlteration(_shapeType, _feature, _configurations);
    }
}

public class ShapePlacementContext
{
    public ShapePlacementContext(string shapeType, string displayType, string differentiator, Shape zoneShape)
    {
        ShapeType = shapeType;
        DisplayType = displayType;
        Differentiator = differentiator;
        ZoneShape = zoneShape;
    }

    public Shape ZoneShape { get; set; }
    public string ShapeType { get; set; }
    public string DisplayType { get; set; }
    public string Differentiator { get; set; }

    /// <summary>
    /// Debug information explaining where the final placement is coming from.
    /// Used by tooling.
    /// </summary>
    public string Source { get; set; }
}
