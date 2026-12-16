using System.Text.Json.Nodes;
using OrchardCore.Deployment;
using OrchardCore.Features.Services;

namespace OrchardCore.Features.Deployment;

public sealed class AllFeaturesDeploymentSource
    : DeploymentSourceBase<AllFeaturesDeploymentStep>
{
    private readonly IModuleService _moduleService;

    public AllFeaturesDeploymentSource(IModuleService moduleService)
    {
        _moduleService = moduleService;
    }

    protected override async Task ProcessAsync(AllFeaturesDeploymentStep step, DeploymentPlanResult result)
    {
        // The features enabled with their dependencies follow them, so they are not exported.
        var features = (await _moduleService.GetAvailableFeaturesAsync())
            .Where(feature => !feature.Descriptor.EnabledWithDependencies)
            .ToArray();
        var featureStep = new JsonObject
        {
            ["name"] = "Feature",
            ["enable"] = JNode.FromObject(features.Where(f => f.IsEnabled).Select(f => f.Descriptor.Id).ToArray()),
        };

        if (!step.IgnoreDisabledFeatures)
        {
            featureStep.Add("disable", JNode.FromObject(features.Where(f => !f.IsEnabled).Select(f => f.Descriptor.Id).ToArray()));
        }

        result.Steps.Add(featureStep);
    }
}
