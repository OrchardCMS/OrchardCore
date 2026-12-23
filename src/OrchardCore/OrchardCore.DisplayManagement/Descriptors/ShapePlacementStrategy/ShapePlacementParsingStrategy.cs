using System.Text.Json;
using Microsoft.Extensions.Hosting;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;

namespace OrchardCore.DisplayManagement.Descriptors.ShapePlacementStrategy;

/// <summary>
/// This component discovers and announces the shape alterations implied by the contents of the Placement.json files.
/// </summary>
public class ShapePlacementParsingStrategy : ShapeTableProvider, IShapeTableHarvester
{
    private readonly IHostEnvironment _hostingEnvironment;
    private readonly IShellFeaturesManager _shellFeaturesManager;
    private readonly IEnumerable<IPlacementNodeFilterProvider> _filterProviders;
    private readonly Dictionary<string, PlacementFile> _placementFileCache = new();

    public ShapePlacementParsingStrategy(
        IHostEnvironment hostingEnvironment,
        IShellFeaturesManager shellFeaturesManager,
        IEnumerable<IPlacementNodeFilterProvider> filterProviders)
    {
        _hostingEnvironment = hostingEnvironment;
        _shellFeaturesManager = shellFeaturesManager;
        _filterProviders = filterProviders;
    }

    public override async ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        var enabledFeatures = (await _shellFeaturesManager.GetEnabledFeaturesAsync())
            .Where(Feature => !builder.ExcludedFeatureIds.Contains(Feature.Id));

        foreach (var featureDescriptor in enabledFeatures)
        {
            await ProcessFeatureDescriptorAsync(builder, featureDescriptor);
        }
    }

    private Task ProcessFeatureDescriptorAsync(ShapeTableBuilder builder, IFeatureInfo featureDescriptor)
    {
        if (!_placementFileCache.TryGetValue(featureDescriptor.Extension.Id, out var placementFile))
        {
            // TODO : (ngm) Replace with configuration Provider and read from that.
            // Dont use JSON Deserializer directly.
            var virtualFileInfo = _hostingEnvironment
                .GetExtensionFileInfo(featureDescriptor.Extension, "placement.json");

            if (virtualFileInfo.Exists)
            {
                using var stream = virtualFileInfo.CreateReadStream();
                placementFile = JsonSerializer.Deserialize<PlacementFile>(stream, JOptions.Default);
            }

            _placementFileCache[featureDescriptor.Extension.Id] = placementFile;
        }

        if (placementFile is not null)
        {
            ProcessPlacementFile(builder, featureDescriptor, placementFile);
        }

        return Task.CompletedTask;
    }

    private void ProcessPlacementFile(ShapeTableBuilder builder, IFeatureInfo featureDescriptor, PlacementFile placementFile)
    {
        foreach (var (shapeType, nodes) in placementFile)
        {
            // The last rule that matches has the priority.
            var rules = nodes.Select(node => new PlacementRule(node, _filterProviders)).Reverse().ToArray();

            builder.Describe(shapeType)
                .From(featureDescriptor)
                .Placement(context => FindPlacement(rules, context));
        }
    }

    private static PlacementInfo FindPlacement(PlacementRule[] rules, ShapePlacementContext context)
    {
        foreach (var rule in rules)
        {
            if (rule.IsMatch(context))
            {
                return rule.Placement;
            }
        }

        return null;
    }
}
