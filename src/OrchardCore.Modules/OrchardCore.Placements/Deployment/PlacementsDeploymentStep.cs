using OrchardCore.Deployment;
using OrchardCore.Localization;

namespace OrchardCore.Placements.Deployment;

/// <summary>
/// Adds placements to a <see cref="DeploymentPlanResult"/>.
/// </summary>
public class PlacementsDeploymentStep : DeploymentStep, IDeploymentStepDescriptor
{
    public static string Name => "Placements";

    public static LocalizationSource Category => CommonLocalizationSources.Development;
}
