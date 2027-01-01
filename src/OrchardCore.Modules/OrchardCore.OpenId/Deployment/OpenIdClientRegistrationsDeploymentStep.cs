using OrchardCore.Deployment;
using OrchardCore.Localization;

namespace OrchardCore.OpenId.Deployment;

/// <summary>
/// Adds the OpenID Connect clients, the default one included, to a <see cref="DeploymentPlanResult"/>.
/// </summary>
public sealed class OpenIdClientRegistrationsDeploymentStep : DeploymentStep, IDeploymentStepDescriptor
{
    public static string Name => "OpenID Client Registrations";

    public static LocalizationSource Category => OpenIdLocalizationSources.OpenIdConnect;

    public static LocalizationSource Title => OpenIdLocalizationSources.ClientRegistrations;
}
