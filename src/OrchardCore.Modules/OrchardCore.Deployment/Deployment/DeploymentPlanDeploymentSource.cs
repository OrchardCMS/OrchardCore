using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using OrchardCore.Json;

namespace OrchardCore.Deployment.Deployment;

public sealed class DeploymentPlanDeploymentSource
    : DeploymentSourceBase<DeploymentPlanDeploymentStep>
{
    private readonly IDeploymentPlanService _deploymentPlanService;
    private readonly IEnumerable<IDeploymentStepFactory> _deploymentStepFactories;
    private readonly JsonSerializerOptions _jsonSerializerOptions;

    public DeploymentPlanDeploymentSource(
        IDeploymentPlanService deploymentPlanService,
        IEnumerable<IDeploymentStepFactory> deploymentStepFactories,
        IOptions<DocumentJsonSerializerOptions> jsonSerializerOptions)
    {
        _deploymentPlanService = deploymentPlanService;
        _deploymentStepFactories = deploymentStepFactories;
        _jsonSerializerOptions = jsonSerializerOptions.Value.SerializerOptions;
    }

    protected override async Task ProcessAsync(DeploymentPlanDeploymentStep step, DeploymentPlanResult result)
    {
        if (!await _deploymentPlanService.DoesUserHavePermissionsAsync())
        {
            return;
        }

        var deploymentPlans = step.IncludeAll
            ? (await _deploymentPlanService.GetAllDeploymentPlansAsync()).ToArray()
            : (await _deploymentPlanService.GetDeploymentPlansAsync(step.DeploymentPlanNames)).ToArray();

        var plans = (from plan in deploymentPlans
                     select new
                     {
                         plan.Name,
                         Steps = (from step in plan.DeploymentSteps
                                  select new
                                  {
                                      Type = GetStepType(_deploymentStepFactories, step),
                                      Step = step,
                                  }).ToArray(),
                     }).ToArray();

        // Adding deployment plans.
        result.Steps.Add(new JsonObject
        {
            ["name"] = "deployment",
            ["Plans"] = JArray.FromObject(plans, _jsonSerializerOptions),
        });
    }

    /// <summary>
    /// A Site Settings Step is generic and its type name is not the <see cref="IDeploymentStepFactory.Name"/>, so its 'Type' is
    /// determined through the factory of its type. A normal step uses the name of its type.
    /// </summary>
    private static string GetStepType(IEnumerable<IDeploymentStepFactory> deploymentStepFactories, DeploymentStep step)
    {
        var stepType = step.GetType();

        var deploymentStepFactory = deploymentStepFactories.FirstOrDefault(f => f.StepType == stepType);

        return deploymentStepFactory?.Name ?? stepType.Name;
    }
}
