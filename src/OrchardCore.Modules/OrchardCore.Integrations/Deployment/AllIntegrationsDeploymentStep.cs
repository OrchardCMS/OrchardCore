using System.Text.Json.Serialization;
using OrchardCore.Deployment;
using OrchardCore.Localization;

namespace OrchardCore.Integrations.Deployment;

/// <summary>
/// Adds all the integrations to a deployment plan.
/// </summary>
public sealed class AllIntegrationsDeploymentStep : DeploymentStep
{
    public override string Name => "AllIntegrations";

    [JsonIgnore]
    public override LocalizationSource Category => CommonLocalizationSources.Configuration;
}
