using OrchardCore.Deployment;
using OrchardCore.Localization;

namespace OrchardCore.Shortcodes.Deployment;

public class AllShortcodeTemplatesDeploymentStep : DeploymentStep, IDeploymentStepDescriptor
{
    public static string Name => "AllShortcodeTemplates";

    public static LocalizationSource Category => CommonLocalizationSources.Content;
}
