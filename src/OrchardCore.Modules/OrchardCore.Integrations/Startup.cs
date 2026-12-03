using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Deployment;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Integrations.Deployment;
using OrchardCore.Integrations.Drivers;
using OrchardCore.Integrations.Models;
using OrchardCore.Integrations.Recipes;
using OrchardCore.Integrations.Services;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.Recipes;
using OrchardCore.Secrets;
using OrchardCore.Security.Permissions;

namespace OrchardCore.Integrations;

public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddIntegrationServices();
        services.AddPermissionProvider<IntegrationPermissionProvider>();
        services.AddNavigationProvider<AdminMenu>();
        services.AddDisplayDriver<Integration, IntegrationDisplayDriver>();
        services.AddDisplayDriver<IntegrationProviderEntry, IntegrationProviderEntryDisplayDriver>();
        services.AddScoped<IntegrationDefaults>();
        services.AddScoped<IModularTenantEvents, ConfiguredIntegrationProvidersEnabler>();
    }
}

[RequireFeatures("OrchardCore.Recipes.Core")]
public sealed class RecipesStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddRecipeExecutionStep<IntegrationsStep>();
    }
}

[RequireFeatures("OrchardCore.Deployment")]
public sealed class DeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDeployment<AllIntegrationsDeploymentSource, AllIntegrationsDeploymentStep, AllIntegrationsDeploymentStepDriver>();
    }
}

[RequireFeatures("OrchardCore.Secrets")]
public sealed class SecretsStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDisplayDriver<SecretMigration, IntegrationSecretMigrationDisplayDriver>();
    }
}
