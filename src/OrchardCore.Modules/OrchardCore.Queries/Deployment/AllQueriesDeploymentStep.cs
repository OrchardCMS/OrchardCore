using OrchardCore.Deployment;
using OrchardCore.Localization;

namespace OrchardCore.Queries.Deployment;

/// <summary>
/// Adds all queries to a <see cref="DeploymentPlanResult"/>.
/// </summary>
public class AllQueriesDeploymentStep : DeploymentStep, IDeploymentStep
{
    public static string Name => "AllQueries";

    public static LocalizationSource Category => CommonLocalizationSources.ContentManagement;
}
