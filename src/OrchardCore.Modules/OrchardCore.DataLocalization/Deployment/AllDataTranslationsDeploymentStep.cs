using OrchardCore.Deployment;
using OrchardCore.Localization;

namespace OrchardCore.DataLocalization.Deployment;

public class AllDataTranslationsDeploymentStep : DeploymentStep, IDeploymentStep
{
    public static string Name => "AllDataTranslations";

    public static LocalizationSource Category => DataLocalizationLocalizationSources.Internationalization;
}
