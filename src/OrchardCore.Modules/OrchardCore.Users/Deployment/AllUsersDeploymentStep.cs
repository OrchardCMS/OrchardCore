using OrchardCore.Deployment;
using OrchardCore.Localization;

namespace OrchardCore.Users.Deployment;

/// <summary>
/// Adds users to a <see cref="DeploymentPlanResult"/>.
/// </summary>
public class AllUsersDeploymentStep : DeploymentStep, IDeploymentStepDescriptor
{
    public static string Name => "AllUsers";

    public static LocalizationSource Category => CommonLocalizationSources.Security;
}
