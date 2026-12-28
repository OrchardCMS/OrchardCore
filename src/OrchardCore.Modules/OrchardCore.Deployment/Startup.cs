using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OrchardCore.Admin;
using OrchardCore.Data;
using OrchardCore.Data.Migration;
using OrchardCore.Deployment.Core;
using OrchardCore.Deployment.Deployment;
using OrchardCore.Deployment.Drivers;
using OrchardCore.Deployment.Indexes;
using OrchardCore.Deployment.Jobs;
using OrchardCore.Deployment.Recipes;
using OrchardCore.Deployment.Steps;
using OrchardCore.Jobs;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.FileStorage;
using OrchardCore.Modules;
using OrchardCore.Deployment.ViewModels;
using OrchardCore.Navigation;
using OrchardCore.Recipes;
using OrchardCore.Security.Permissions;

namespace OrchardCore.Deployment;

public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.TryAddTransient<FileCreationService>();
        services.AddDeploymentServices();

        services.AddNavigationProvider<AdminMenu>();
        services.AddPermissionProvider<Permissions>();

        services.AddSingleton<IDeploymentTargetProvider, FileDownloadDeploymentTargetProvider>();

        // Register the fallback type for unknown deployment steps (e.g., when a feature is disabled).
        services.AddJsonDerivedTypeFallback<DeploymentStep, UnknownDeploymentStep>();
        services.AddDisplayDriver<DeploymentStep, UnknownDeploymentStepDriver>();

        // Custom File deployment step
        services.AddDeployment<CustomFileDeploymentSource, CustomFileDeploymentStep, CustomFileDeploymentStepDriver>();

        // Recipe File deployment step
        services.AddDeploymentWithoutSource<RecipeFileDeploymentStep, RecipeFileDeploymentStepDriver>();

        services.AddIndexProvider<DeploymentPlanIndexProvider>();
        services.AddDataMigration<Migrations>();

        services.AddScoped<IDeploymentPlanService, DeploymentPlanService>();

        // Builds the rows of the deployment plans admin list.
        services.AddDisplayDriver<DeploymentPlanEntry, DeploymentPlanEntryDisplayDriver>();

        // Build the editors of the pages creating and editing a deployment plan, and of the import pages.
        services.AddDisplayDriver<CreateDeploymentPlanViewModel, DeploymentPlanDisplayDriver>();
        services.AddDisplayDriver<ImportPackageViewModel, ImportPackageDisplayDriver>();
        services.AddDisplayDriver<ImportJsonViewModel, ImportJsonDisplayDriver>();

        services.AddDeployment<DeploymentPlanDeploymentSource, DeploymentPlanDeploymentStep, DeploymentPlanDeploymentStepDriver>();

        services.AddDeployment<JsonRecipeDeploymentSource, JsonRecipeDeploymentStep, JsonRecipeDeploymentStepDriver>();

    }
}

[RequireFeatures("OrchardCore.Recipes.Core")]
public sealed class RecipesStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddRecipeExecutionStep<DeploymentPlansRecipeStep>();
    }
}

/// <summary>
/// Imports the deployment packages uploaded from the admin as jobs when the Jobs feature is enabled. Without it, a
/// package is imported in the request.
/// </summary>
[RequireFeatures("OrchardCore.Jobs")]
public sealed class JobsStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddJob<DeploymentImportJob>(DeploymentImportJob.Name, job =>
        {
            job.Title = DeploymentLocalizationSources.ImportJobTitle;
            job.Description = DeploymentLocalizationSources.ImportJobDescription;
        });

        // Deletes the files of a package whose run ended without importing it.
        services.AddScoped<IJobRunHandler, DeploymentImportJobRunHandler>();
    }
}
