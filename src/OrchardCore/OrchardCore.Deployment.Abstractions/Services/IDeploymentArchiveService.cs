using OrchardCore.Recipes.Models;

namespace OrchardCore.Deployment.Services;

/// <summary>Builds deployment archives using the registered deployment sources.</summary>
public interface IDeploymentArchiveService
{
    /// <summary>Creates a ZIP stream. Disposing the returned stream removes its temporary archive.</summary>
    /// <param name="plan">The deployment plan to export.</param>
    /// <param name="recipe">The metadata of the exported recipe.</param>
    /// <param name="cancellationToken">Cancels the creation of the archive, for instance when the caller is gone.</param>
    Task<Stream> CreateAsync(DeploymentPlan plan, RecipeDescriptor recipe, CancellationToken cancellationToken = default);
}
