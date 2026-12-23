using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Descriptors.ShapePlacementStrategy;
using OrchardCore.DisplayManagement.Handlers;

namespace OrchardCore.Placements.Services;

public class PlacementProvider : IShapePlacementProvider
{
    // The placements are a cached instance that is replaced when a rule changes, and so is their resolver.
    private static readonly ConditionalWeakTable<IReadOnlyDictionary<string, PlacementNode[]>, IPlacementInfoResolver> s_resolvers = [];

    private readonly PlacementsManager _placementsManager;
    private readonly IEnumerable<IPlacementNodeFilterProvider> _filterProviders;
    private Task<IPlacementInfoResolver> _resolver;

    public PlacementProvider(
        PlacementsManager placementsManager,
        IEnumerable<IPlacementNodeFilterProvider> filterProviders)
    {
        _placementsManager = placementsManager;
        _filterProviders = filterProviders;
    }

    public Task<IPlacementInfoResolver> BuildPlacementInfoResolverAsync(IBuildShapeContext context)
        => _resolver ??= GetResolverAsync();

    private async Task<IPlacementInfoResolver> GetResolverAsync()
    {
        var placements = await _placementsManager.ListShapePlacementsAsync();

        return s_resolvers.GetValue(placements, placements => new PlacementInfoResolver(placements, _filterProviders));
    }

    private sealed class PlacementInfoResolver : IPlacementInfoResolver
    {
        private readonly IReadOnlyDictionary<string, PlacementNode[]> _placements;
        private readonly IEnumerable<IPlacementNodeFilterProvider> _filterProviders;

        // The rules are created when a shape type is first placed, so that an invalid one only affects its own shapes.
        private readonly ConcurrentDictionary<string, PlacementRule[]> _rules = new();

        public PlacementInfoResolver(
            IReadOnlyDictionary<string, PlacementNode[]> placements,
            IEnumerable<IPlacementNodeFilterProvider> filterProviders)
        {
            _placements = placements;
            _filterProviders = filterProviders;
        }

        public PlacementInfo ResolvePlacement(ShapePlacementContext placementContext)
        {
            var shapeType = placementContext.ShapeType;

            if (!_rules.TryGetValue(shapeType, out var rules))
            {
                if (!_placements.TryGetValue(shapeType, out var nodes))
                {
                    return null;
                }

                rules = Array.ConvertAll(nodes, node => new PlacementRule(node, _filterProviders, "OrchardCore.Placements"));
                _rules[shapeType] = rules;
            }

            PlacementInfo placement = null;

            // Each rule that matches completes the previous ones, or replaces their location.
            foreach (var rule in rules)
            {
                if (rule.IsMatch(placementContext))
                {
                    placement = placement.Combine(rule.Placement);
                }
            }

            return placement;
        }
    }
}
