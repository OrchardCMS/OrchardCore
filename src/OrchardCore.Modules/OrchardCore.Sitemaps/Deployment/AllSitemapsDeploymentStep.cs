using OrchardCore.Deployment;
using OrchardCore.Localization;

namespace OrchardCore.Sitemaps.Deployment;

public sealed class AllSitemapsDeploymentStep : DeploymentStep, IDeploymentStepDescriptor
{
    public static string Name => "AllSitemaps";

    public static LocalizationSource Category => CommonLocalizationSources.ContentManagement;
}
