using OrchardCore.Deployment;
using OrchardCore.Localization;

namespace OrchardCore.Settings.Deployment;

/// <summary>
/// Adds a site setting from the properties dictionary to a <see cref="DeploymentPlanResult"/>.
/// </summary>
public class SiteSettingsPropertyDeploymentStep<TModel> : DeploymentStep, IDeploymentStepDescriptor where TModel : class, new()
{
    private static readonly string s_name = typeof(TModel).Name + "_SiteSettingsPropertyDeploymentStep";

    public static string Name => s_name;

    public static LocalizationSource Category => CommonLocalizationSources.Configuration;
}
