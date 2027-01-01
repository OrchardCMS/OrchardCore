using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Admin;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.ContentManagement.Handlers;
using OrchardCore.Data;
using OrchardCore.Data.Migration;
using OrchardCore.Deployment;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Layers.Deployment;
using OrchardCore.Layers.Drivers;
using OrchardCore.Layers.Handlers;
using OrchardCore.Layers.Indexes;
using OrchardCore.Layers.Models;
using OrchardCore.Layers.Recipes;
using OrchardCore.Layers.Services;
using OrchardCore.Layers.ViewModels;
using OrchardCore.Liquid;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.Recipes;
using OrchardCore.Scripting;
using OrchardCore.Security.Permissions;

namespace OrchardCore.Layers;

public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddSiteDisplayDriver<LayerSiteSettingsDisplayDriver>();
        services.AddScoped<IContentDisplayDriver, LayerMetadataWelder>();

        // Builds the rows of the layers admin list.
        services.AddDisplayDriver<Layer, LayerDisplayDriver>();

        // Builds the editor of the pages creating and editing a layer.
        services.AddDisplayDriver<LayerEditViewModel, LayerEditDisplayDriver>();
        services.AddNavigationProvider<AdminMenu>();

        // The permission provider is registered by the core feature. Registering its type here too associates it with
        // this feature, so that the role editor lists the permission under its name when it is enabled.
        services.AddScoped<Permissions>();
    }
}

/// <summary>
/// Renders the widgets of the layers and provides their services, for the modules managing them with their own admin pages.
/// </summary>
[Feature("OrchardCore.Layers.Core")]
public sealed class LayersCoreStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        // The filter is resolved from the container instead of being activated by reflection on each request.
        services.AddTransient<LayerFilter>();
        services.Configure<MvcOptions>((options) =>
        {
            options.Filters.AddService<LayerFilter>();
        });

        services.AddContentPart<LayerMetadata>();
        services.AddScoped<ILayerService, LayerService>();
        services.AddScoped<IContentHandler, LayerMetadataHandler>();
        services.AddIndexProvider<LayerMetadataIndexProvider>();
        services.AddDataMigration<Migrations>();
        services.AddPermissionProvider<Permissions>();
        services.AddSingleton<IGlobalMethodProvider, DefaultLayersMethodProvider>();
    }
}

[Feature("OrchardCore.Layers.Core")]
[RequireFeatures("OrchardCore.Recipes.Core")]
public sealed class LayersRecipesStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddRecipeExecutionStep<LayerStep>();
    }
}

[Feature("OrchardCore.Layers.Core")]
[RequireFeatures("OrchardCore.Deployment")]
public sealed class LayersDeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDeployment<AllLayersDeploymentSource, AllLayersDeploymentStep, AllLayersDeploymentStepDriver>();
    }
}
