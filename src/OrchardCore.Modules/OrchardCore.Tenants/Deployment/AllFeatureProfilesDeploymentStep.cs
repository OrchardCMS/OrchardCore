using OrchardCore.Deployment;
using OrchardCore.Localization;

namespace OrchardCore.Tenants.Deployment;

public class AllFeatureProfilesDeploymentStep : DeploymentStep, IDeploymentStepDescriptor
{
    public static string Name => "AllFeatureProfiles";

    public static LocalizationSource Category => CommonLocalizationSources.Infrastructure;
}
