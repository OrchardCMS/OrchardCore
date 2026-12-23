using OrchardCore.Environment.Extensions.Features;

namespace OrchardCore.DisplayManagement.Descriptors;

public sealed class FeatureShapeDescriptor : ShapeDescriptor
{
    public FeatureShapeDescriptor(IFeatureInfo feature, string shapeType)
        : this(feature, shapeType, requiredFeatureIds: null)
    {
    }

    public FeatureShapeDescriptor(IFeatureInfo feature, string shapeType, IList<string> requiredFeatureIds)
    {
        Feature = feature;
        ShapeType = shapeType;
        RequiredFeatureIds = requiredFeatureIds ?? [];
    }

    public IFeatureInfo Feature { get; }

    /// <summary>
    /// The feature ids that must be enabled (as checked by <see cref="Modules.RequireFeaturesAttribute"/>
    /// on the <see cref="IShapeTableProvider"/> that produced this descriptor) for it to apply.
    /// This is tracked separately from <see cref="Feature"/> because these descriptors are cached
    /// statically and reused across tenants/shells: a provider gated by RequireFeatures only runs
    /// (and is only added to <c>s_shapeDescriptors</c>) for shells that satisfy the gate, but once
    /// cached the entry would otherwise be reused for any other shell where <see cref="Feature"/>
    /// happens to be enabled too, even if that shell does not satisfy the original RequireFeatures
    /// gate (e.g. a shape provider attributed to its owning extension's feature id because it has no
    /// explicit [Feature] attribute of its own).
    /// </summary>
    public IList<string> RequiredFeatureIds { get; }
}

public sealed class ShapeDescriptorIndex : ShapeDescriptor
{
    private readonly List<FeatureShapeDescriptor> _alterationDescriptors = [];
    private readonly Func<ShapePlacementContext, PlacementInfo> _calculatePlacement;

    public ShapeDescriptorIndex(
        string shapeType,
        IEnumerable<FeatureShapeDescriptor> alterations)
    {
        ArgumentException.ThrowIfNullOrEmpty(shapeType);

        ShapeType = shapeType;

        var displaying = new List<Func<ShapeDisplayContext, ValueTask>>();
        var bindingSources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var alterationDescriptor in alterations)
        {
            _alterationDescriptors.Add(alterationDescriptor);

            Wrappers = Wrappers.AddRange(alterationDescriptor.Wrappers);
            displaying.AddRange(alterationDescriptor.Displaying);

            foreach (var binding in alterationDescriptor.Bindings)
            {
                // Only add the first binding for each binding source. This ensures that only the
                // first binding of a extension is used, and that overrides are not ignored.
                if (bindingSources.Add(binding.Value.BindingSource))
                {
                    Bindings[binding.Key] = binding.Value;
                }
            }
        }

        Displaying = displaying.ToArray();

        // The delegate is cached, as converting the method group would allocate a delegate on each placement.
        _calculatePlacement = CalculatePlacement;
    }

    public override Func<ShapePlacementContext, PlacementInfo> Placement => _calculatePlacement;

    private PlacementInfo CalculatePlacement(ShapePlacementContext ctx)
    {
        for (var i = _alterationDescriptors.Count - 1; i >= 0; i--)
        {
            if (_alterationDescriptors[i].Placement(ctx) is { } info)
            {
                return info;
            }
        }

        return DefaultPlacementAction(ctx);
    }
}
