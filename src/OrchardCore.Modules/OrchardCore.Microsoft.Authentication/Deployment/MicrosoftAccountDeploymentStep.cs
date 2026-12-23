using OrchardCore.Deployment;
using OrchardCore.Localization;

namespace OrchardCore.Microsoft.Authentication.Deployment;

public sealed class MicrosoftAccountDeploymentStep : DeploymentStep, IDeploymentStepDescriptor
{
    public static string Name => "MicrosoftAccount";

    public static LocalizationSource Category => MicrosoftAuthenticationLocalizationSources.MicrosoftAuthentication;
}
