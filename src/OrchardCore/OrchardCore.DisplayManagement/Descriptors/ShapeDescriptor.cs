namespace OrchardCore.DisplayManagement.Descriptors;

/// <summary>
/// Describes a shape type: its templates, its placement, its wrappers and its event handlers.
/// </summary>
public class ShapeDescriptor
{
    private Func<ShapePlacementContext, PlacementInfo> _placement;

    /// <summary>
    /// The shape type, without any alternate part.
    /// </summary>
    public string ShapeType { get; set; }

    /// <summary>
    /// Where the template of the shape type comes from, for diagnostics.
    /// </summary>
    public string BindingSource
        => Bindings.TryGetValue(ShapeType, out var binding) ? binding.BindingSource : null;

    /// <summary>
    /// The templates by shape type or alternate name.
    /// </summary>
    public IDictionary<string, ShapeBinding> Bindings { get; } = new Dictionary<string, ShapeBinding>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The handlers called when a shape is about to be rendered.
    /// </summary>
    public IReadOnlyList<Func<ShapeDisplayContext, ValueTask>> Displaying { get; set; } = [];

    /// <summary>
    /// Finds the placement of a shape, or returns <see langword="null"/>.
    /// </summary>
    public virtual Func<ShapePlacementContext, PlacementInfo> Placement
    {
        get => _placement ??= DefaultPlacementAction;
        set => _placement = value;
    }

    /// <summary>
    /// The location of the shapes that no placement matches.
    /// </summary>
    public string DefaultPlacement { get; set; }

    /// <summary>
    /// The shape types rendered around the shapes of this type.
    /// </summary>
    public AlternateSet Wrappers { get; set; } = AlternateSet.Empty;

    protected PlacementInfo DefaultPlacementAction(ShapePlacementContext context)
    {
        // A null default placement means no default placement is specified
        if (DefaultPlacement == null)
        {
            return null;
        }

        return PlacementInfo.FromLocation(DefaultPlacement);
    }
}

/// <summary>
/// The template of a shape type or an alternate.
/// </summary>
public sealed class ShapeBinding
{
    /// <summary>
    /// The shape type or alternate the template is for.
    /// </summary>
    public string BindingName { get; set; }

    /// <summary>
    /// Where the template comes from, for instance the path of a file, for diagnostics.
    /// </summary>
    public string BindingSource { get; set; }

    /// <summary>
    /// Renders a shape with the template.
    /// </summary>
    public Func<ShapeRenderContext, ValueTask> RenderAsync { get; set; }
}

/// <summary>
/// Given to the handlers of a shape type when a shape is about to be rendered.
/// </summary>
public readonly struct ShapeDisplayContext
{
    public ShapeDisplayContext(Shape shape, IServiceProvider serviceProvider)
    {
        Shape = shape;
        ServiceProvider = serviceProvider;
    }

    /// <summary>
    /// The shape that is about to be rendered.
    /// </summary>
    public Shape Shape { get; }

    /// <summary>
    /// The services of the current scope.
    /// </summary>
    public IServiceProvider ServiceProvider { get; }
}
