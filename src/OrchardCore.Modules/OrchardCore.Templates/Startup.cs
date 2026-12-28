using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Admin;
using OrchardCore.ContentTypes.Editors;
using OrchardCore.Deployment;
using OrchardCore.DisplayManagement;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.Recipes;
using OrchardCore.Security.Permissions;
using OrchardCore.Templates.Deployment;
using OrchardCore.Templates.Recipes;
using OrchardCore.Templates.Services;
using OrchardCore.Templates.ViewModels;
using OrchardCore.Templates.Drivers;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Templates.Settings;
using OrchardCore.Templates.Models;
using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.DisplayManagement.Implementation;

namespace OrchardCore.Templates;

public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddResourceConfiguration<ResourceManagementOptionsConfiguration>();

        // Builds the rows of the templates admin list, shared by the site and admin template lists.
        services.AddDisplayDriver<TemplateEntry, TemplateEntryDisplayDriver>();

        // Builds the editor of a template, shared by the site and admin templates.
        services.AddDisplayDriver<TemplateViewModel, TemplateDisplayDriver>();

        // The permission providers are registered by the core feature. Registering their types here too associates them
        // with this feature, so that the role editor lists the permissions under its name when it is enabled.
        services.AddScoped<Permissions>();
        services.AddScoped<AdminTemplatesPermissions>();

        services.AddNavigationProvider<AdminMenu>();

        // Template shortcuts in settings
        services.AddScoped<IContentPartDefinitionDisplayDriver, TemplateContentPartDefinitionDriver>();
        services.AddScoped<IContentTypeDefinitionDisplayDriver, TemplateContentTypeDefinitionDriver>();
        services.AddScoped<IContentTypePartDefinitionDisplayDriver, TemplateContentTypePartDefinitionDriver>();
    }
}

/// <summary>
/// Renders the templates and provides their services, for the modules managing them with their own admin pages.
/// </summary>
[Feature("OrchardCore.Templates.Core")]
public sealed class TemplatesCoreStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<IShapeBindingResolver, TemplatesShapeBindingResolver>();
        services.AddScoped<PreviewTemplatesProvider>();
        services.AddScoped<TemplatesManager>();
        services.AddScoped<TemplateOverridesManager>();
        services.AddPermissionProvider<Permissions>();

        // Used by the services and pages shared by the site and admin templates, even when the admin templates are not rendered.
        services.AddScoped<AdminTemplatesManager>();
        services.AddPermissionProvider<AdminTemplatesPermissions>();
    }
}

[Feature("OrchardCore.Templates.Core")]
[RequireFeatures("OrchardCore.Recipes.Core")]
public sealed class TemplatesRecipesStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddRecipeExecutionStep<TemplateStep>();
    }
}

[Feature("OrchardCore.Templates.Core")]
[RequireFeatures("OrchardCore.Deployment")]
public sealed class TemplatesDeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDeployment<AllTemplatesDeploymentSource, AllTemplatesDeploymentStep, AllTemplatesDeploymentStepDriver>();
    }
}

[Feature("OrchardCore.AdminTemplates")]
public sealed class AdminTemplatesStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddNavigationProvider<AdminTemplatesAdminMenu>();
    }
}

/// <summary>
/// Renders the admin templates and provides their services, for the modules managing them with their own admin pages.
/// </summary>
[Feature("OrchardCore.AdminTemplates.Core")]
public sealed class AdminTemplatesCoreStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<IShapeBindingResolver, AdminTemplatesShapeBindingResolver>();
        services.AddScoped<AdminPreviewTemplatesProvider>();
    }
}

[Feature("OrchardCore.AdminTemplates.Core")]
[RequireFeatures("OrchardCore.Recipes.Core")]
public sealed class AdminTemplatesRecipesStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddRecipeExecutionStep<AdminTemplateStep>();
    }
}

[Feature("OrchardCore.AdminTemplates.Core")]
[RequireFeatures("OrchardCore.Deployment")]
public sealed class AdminTemplatesDeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDeployment<AllAdminTemplatesDeploymentSource, AllAdminTemplatesDeploymentStep, AllAdminTemplatesDeploymentStepDriver>();
    }
}

[Feature("OrchardCore.Templates.Assisted")]
public sealed class AssistedTemplatesStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        // The alternates of the templates, suggested by the providers, e.g. of the Shape Tracing feature for the content types.
        services.AddScoped<TemplateAlternatesService>();
        services.AddDisplayDriver<TemplateAlternateEntry, TemplateAlternateEntryDisplayDriver>();
        services.AddDisplayDriver<SourceTemplateEntry, SourceTemplateEntryDisplayDriver>();
    }
}

/// <summary>
/// Provides the services listing the templates of the themes and features, for the modules managing the templates with
/// their own admin pages.
/// </summary>
[Feature("OrchardCore.Templates.Assisted.Core")]
public sealed class AssistedTemplatesCoreStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        // Lists the templates of the active theme, and of other sources, to view and override them.
        services.AddScoped<ShapeTemplateFiles>();
        services.AddScoped<SourceTemplatesService>();
        services.AddScoped<ITemplateSource, ThemeTemplateSource>();
        services.AddScoped<ITemplateSource, FeatureTemplateSource>();
        services.AddScoped<ActiveThemes>();
    }
}

[Feature("OrchardCore.Templates.ShapeTracing")]
public sealed class ShapeTracingStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<ITemplateAlternatesProvider, ContentTemplateAlternatesProvider>();

        // Inspects the shapes a content item renders, from the templates lists and the actions of the content items.
        services.AddScoped<ShapeInspector>();
        services.AddScoped<IShapeDisplayEvents>(serviceProvider => serviceProvider.GetRequiredService<ShapeInspector>());
        services.AddScoped<TemplateInspectionService>();
        services.AddScoped<IContentDisplayDriver, TemplateInspectorContentDisplayDriver>();
    }
}
