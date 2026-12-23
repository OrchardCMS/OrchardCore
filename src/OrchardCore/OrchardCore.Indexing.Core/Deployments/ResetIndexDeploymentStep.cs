using OrchardCore.Deployment;
using OrchardCore.Indexing.Core.Recipes;
using OrchardCore.Localization;

namespace OrchardCore.Indexing.Core.Deployments;

public sealed class ResetIndexDeploymentStep : DeploymentStep, IDeploymentStepDescriptor
{
    public static string Name => ResetIndexStep.Key;

    public static LocalizationSource Category => IndexingLocalizationSources.Indexing;

    public static LocalizationSource Title => IndexingLocalizationSources.ResetIndexes;

    public bool IncludeAll { get; set; }

    public string[] IndexNames { get; set; }
}
