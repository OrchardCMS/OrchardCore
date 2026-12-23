namespace OrchardCore.DisplayManagement.Descriptors.ShapePlacementStrategy;

/// <summary>
/// A <see cref="PlacementNode"/> that is ready to be evaluated: its location is parsed, and its filters are created.
/// </summary>
/// <remarks>
/// It is created once and evaluated for each shape, by several requests at the same time.
/// </remarks>
public sealed class PlacementRule
{
    private readonly string _displayType;
    private readonly string _differentiator;
    private readonly Func<ShapePlacementContext, bool>[] _filters;

    /// <summary>
    /// Creates the rule of a node.
    /// </summary>
    /// <param name="node">The node of a placement file, or of another store.</param>
    /// <param name="filterProviders">The providers of the filters. A filter without any provider is ignored.</param>
    /// <param name="source">The source of the placement, for diagnostics.</param>
    public PlacementRule(PlacementNode node, IEnumerable<IPlacementNodeFilterProvider> filterProviders, string source = null)
    {
        _displayType = node.DisplayType;
        _differentiator = node.Differentiator;
        _filters = CreateFilters(node.Filters, filterProviders);

        // The tab and card names of a rule are data, translated with data localization.
        Placement = new PlacementInfo(
            node.Location,
            source,
            node.ShapeType,
            defaultPosition: null,
            node.Alternates,
            node.Wrappers,
            isDataOwned: true);
    }

    /// <summary>
    /// The placement of the shapes that match the rule.
    /// </summary>
    public PlacementInfo Placement { get; }

    /// <summary>
    /// Whether a shape matches the display type, the differentiator and all the filters of the rule.
    /// </summary>
    public bool IsMatch(ShapePlacementContext context)
    {
        if (!string.IsNullOrEmpty(_displayType) && _displayType != context.DisplayType)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(_differentiator) && _differentiator != context.Differentiator)
        {
            return false;
        }

        foreach (var filter in _filters)
        {
            if (!filter(context))
            {
                return false;
            }
        }

        return true;
    }

    private static Func<ShapePlacementContext, bool>[] CreateFilters(
        IDictionary<string, object> expressions,
        IEnumerable<IPlacementNodeFilterProvider> providers)
    {
        if (expressions.Count == 0)
        {
            return [];
        }

        var filters = new List<Func<ShapePlacementContext, bool>>();

        foreach (var (key, expression) in expressions)
        {
            var alternatives = providers
                .Where(provider => provider.Key == key)
                .Select(provider => provider.CreateFilter(expression))
                .ToArray();

            if (alternatives.Length == 1)
            {
                filters.Add(alternatives[0]);
            }
            else if (alternatives.Length > 1)
            {
                // The providers of the same filter extend it.
                filters.Add(context => Array.Exists(alternatives, filter => filter(context)));
            }
        }

        return filters.ToArray();
    }
}
