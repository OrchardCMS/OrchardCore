using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Handlers;

namespace OrchardCore.DisplayManagement;

public abstract class BaseDisplayManager
{
    private readonly IEnumerable<IShapePlacementProvider> _placementProviders;

    protected BaseDisplayManager(IEnumerable<IShapePlacementProvider> placementProviders)
    {
        _placementProviders = placementProviders;
    }

    protected async Task BindPlacementAsync(IBuildShapeContext context)
    {
        var resolvers = new List<IPlacementInfoResolver>();

        foreach (var provider in _placementProviders)
        {
            var resolver = await provider.BuildPlacementInfoResolverAsync(context);

            if (resolver != null)
            {
                resolvers.Add(resolver);
            }
        }

        context.FindPlacement = (shapeType, differentiator, displayType, displayContext) => FindPlacementImpl(resolvers, shapeType, differentiator, displayType, displayContext);
    }

    private static PlacementInfo FindPlacementImpl(List<IPlacementInfoResolver> placementResolvers, string shapeType, string differentiator, string displayType, IBuildShapeContext context)
    {
        var delimiterIndex = shapeType.IndexOf("__", StringComparison.Ordinal);

        if (delimiterIndex > 0)
        {
            shapeType = shapeType[..delimiterIndex];
        }

        var placementContext = new ShapePlacementContext(
            shapeType,
            displayType,
            differentiator,
            context.Shape
        );

        PlacementInfo result = null;

        for (var i = 0; i < placementResolvers.Count; i++)
        {
            var placement = placementResolvers[i].ResolvePlacement(placementContext);
            result = PlacementInfoExtensions.Combine(result, placement);
        }

        return result;
    }

    /// <summary>
    /// Creates the shape that holds the ones added by the drivers. Its zones render the tabs, the cards and the columns
    /// that the placement defines.
    /// </summary>
    protected static Shape CreateContentShape(string shapeType, object model)
        => new(shapeType, model) { ZoneType = "ContentZone" };
}
