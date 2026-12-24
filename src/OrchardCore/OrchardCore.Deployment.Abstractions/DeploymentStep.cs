namespace OrchardCore.Deployment;

/// <summary>
/// The base class of the deployment steps, used wherever steps are handled as a family, for example the steps of a
/// <see cref="DeploymentPlan"/>, their display drivers and their polymorphic serialization.
/// </summary>
/// <remarks>
/// It holds the persisted <see cref="Id"/> of the step. Every step also implements <see cref="IDeploymentStepDescriptor"/>,
/// which declares the metadata of the step as static members, never persisted.
/// </remarks>
public abstract class DeploymentStep
{
    /// <summary>
    /// Gets or sets the identifier of the step in its deployment plan.
    /// </summary>
    public string Id { get; set; }
}
