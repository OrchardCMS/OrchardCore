using OrchardCore.Deployment;
using OrchardCore.Localization;

namespace OrchardCore.Tenants.Deployment;

public class AllFeatureProfilesDeploymentStep : DeploymentStep, IDeploymentStep
{
    public static string Name => "AllFeatureProfiles";

    public static LocalizationSource Category => CommonLocalizationSources.Infrastructure;
}
