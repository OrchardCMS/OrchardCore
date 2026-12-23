using OrchardCore.Environment.Extensions.Features;

namespace OrchardCore.DisplayManagement.Descriptors;

public class ShapeTableBuilder
{
    private readonly IList<ShapeAlterationBuilder> _alterationBuilders = [];
    private readonly IFeatureInfo _feature;

    public ShapeTableBuilder(IFeatureInfo feature, IReadOnlyCollection<string> excludedFeatureIds = null)
    {
        _feature = feature;
        ExcludedFeatureIds = excludedFeatureIds ?? new HashSet<string>();
    }

    /// <summary>
    /// Gets the feature IDs whose descriptors are already cached for the current shape table provider type.
    /// Descriptors contributed by other provider types do not exclude a feature. For an <see cref="IShapeTableHarvester"/>,
    /// they include the features that it already searched and that have no descriptor.
    /// </summary>
    public IReadOnlyCollection<string> ExcludedFeatureIds { get; }

    internal IFeatureInfo Feature => _feature;

    public ShapeAlterationBuilder Describe(string shapeType)
    {
        var alterationBuilder = new ShapeAlterationBuilder(_feature, shapeType);
        _alterationBuilders.Add(alterationBuilder);
        return alterationBuilder;
    }

    public IEnumerable<ShapeAlteration> BuildAlterations()
    {
        return _alterationBuilders.Select(b => b.Build());
    }
}
