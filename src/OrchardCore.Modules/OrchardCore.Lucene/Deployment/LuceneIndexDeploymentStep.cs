using OrchardCore.Deployment;
using OrchardCore.Localization;

namespace OrchardCore.Lucene.Deployment;

/// <summary>
/// Adds layers to a <see cref="DeploymentPlanResult"/>.
/// </summary>
public class LuceneIndexDeploymentStep : DeploymentStep, IDeploymentStepDescriptor
{
    public static string Name => "LuceneIndex";

    public static LocalizationSource Category => CommonLocalizationSources.Search;

    public static LocalizationSource Title => LuceneLocalizationSources.LuceneSearchIndexes;

    public bool IncludeAll { get; set; } = true;

    public string[] IndexNames { get; set; }
}
