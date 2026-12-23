namespace OrchardCore.Deployment;

/// <summary>Resolves the factory identity used by deployment recipes and management contracts.</summary>
public static class DeploymentStepTypeResolver
{
    /// <summary>Gets the name of the factory that creates the type of the step, otherwise the name of that type. They differ for generic steps, such as the site settings steps.</summary>
    public static string Resolve(DeploymentStep step, IEnumerable<IDeploymentStepFactory> factories)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(factories);

        var stepType = step.GetType();

        return factories.FirstOrDefault(factory => factory.StepType == stepType)?.Name ?? stepType.Name;
    }
}
