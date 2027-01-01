using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Admin;
using OrchardCore.AdminMenu.AdminNodes;
using OrchardCore.AdminMenu.Deployment;
using OrchardCore.AdminMenu.Recipes;
using OrchardCore.AdminMenu.Services;
using OrchardCore.AdminMenu.ViewModels;
using OrchardCore.AdminMenu.Drivers;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Data.Migration;
using OrchardCore.Deployment;
using OrchardCore.Localization.Data;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.Recipes;
using OrchardCore.Security.Permissions;

namespace OrchardCore.AdminMenu;

public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddPermissionProvider<Permissions>();
        services.AddNavigationProvider<AdminMenu>();

        services.AddScoped<IAdminMenuService, AdminMenuService>();

        // Builds the rows of the admin menus list.
        services.AddDisplayDriver<AdminMenuEntry, AdminMenuEntryDisplayDriver>();

        // Build the editors of the pages creating and editing an admin menu.
        services.AddDisplayDriver<AdminMenuCreateViewModel, AdminMenuCreateDisplayDriver>();
        services.AddDisplayDriver<AdminMenuEditViewModel, AdminMenuEditDisplayDriver>();

        // Adds the position of an existing admin node to its editor.
        services.AddDisplayDriver<MenuItem, AdminNodePositionDisplayDriver>();
        services.AddScoped<IAdminMenuAccessor, AdminMenuAccessor>();
        services.AddScoped<AdminMenuNavigationProvidersCoordinator>();

        // placeholder treeNode
        services.AddAdminNode<PlaceholderAdminNode, PlaceholderAdminNodeNavigationBuilder, PlaceholderAdminNodeDriver>();

        // link treeNode
        services.AddAdminNode<LinkAdminNode, LinkAdminNodeNavigationBuilder, LinkAdminNodeDriver>();

        // Migrate admin menu to the 3.0 format.
        services.AddDataMigration<Migrations>();

    }
}

[RequireFeatures("OrchardCore.Recipes.Core")]
public sealed class RecipesStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddRecipeExecutionStep<AdminMenuStep>();
    }
}

[RequireFeatures("OrchardCore.Deployment")]
public sealed class DeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDeployment<AdminMenuDeploymentSource, AdminMenuDeploymentStep, AdminMenuDeploymentStepDriver>();
    }
}

[RequireFeatures("OrchardCore.DataLocalization")]
public sealed class DataLocalizationStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<ILocalizationDataProvider, AdminMenuDataLocalizationProvider>();
        services.AddScoped<ILocalizationDataProvider, LinkAdminNodeDataLocalizationProvider>();
        services.AddScoped<ILocalizationDataProvider, PlaceholderAdminNodeDataLocalizationProvider>();
    }
}
