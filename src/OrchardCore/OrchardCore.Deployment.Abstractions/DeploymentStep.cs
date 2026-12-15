namespace OrchardCore.Deployment;

/// <summary>
/// The base class of the deployment steps, used wherever steps are handled as a family, for example the steps of a
/// <see cref="DeploymentPlan"/>, their display drivers and their polymorphic serialization.
/// </summary>
/// <remarks>
/// An interface with static abstract members can't be used as a type argument, so <see cref="IDeploymentStep"/>
/// can't replace this class. It only provides the persisted <see cref="Id"/>; every step also implements
/// <see cref="IDeploymentStep"/>, which declares the metadata of the step.
/// </remarks>
public abstract class DeploymentStep
{
    public string Id { get; set; }
}
