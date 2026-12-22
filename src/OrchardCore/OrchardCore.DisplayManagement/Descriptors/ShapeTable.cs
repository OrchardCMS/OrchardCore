namespace OrchardCore.DisplayManagement.Descriptors;

/// <summary>
/// The shape types of the enabled features and of a theme: their templates, placements and event handlers.
/// </summary>
public class ShapeTable
{
    public ShapeTable(IDictionary<string, ShapeDescriptor> descriptors, IDictionary<string, ShapeBinding> bindings)
    {
        Descriptors = descriptors;
        Bindings = bindings;
        ResolvedBindings = new ShapeBindings(bindings);
    }

    /// <summary>
    /// The descriptors by shape type.
    /// </summary>
    public IDictionary<string, ShapeDescriptor> Descriptors { get; }

    /// <summary>
    /// The templates by shape type or alternate name.
    /// </summary>
    public IDictionary<string, ShapeBinding> Bindings { get; }

    internal ShapeBindings ResolvedBindings { get; }

    /// <summary>
    /// Returns the descriptor of a shape type, or <see langword="null"/>. The descriptor of <c>Widget__Menu</c> is
    /// the one of <c>Widget</c>.
    /// </summary>
    public ShapeDescriptor GetDescriptor(string shapeType)
    {
        if (!Descriptors.TryGetValue(shapeType, out var descriptor))
        {
            var index = shapeType.IndexOf("__", StringComparison.Ordinal);

            if (index > 0)
            {
                Descriptors.TryGetValue(shapeType[..index], out descriptor);
            }
        }

        return descriptor;
    }
}
