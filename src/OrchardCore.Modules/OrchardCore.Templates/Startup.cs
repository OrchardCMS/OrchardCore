using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Admin;
using OrchardCore.ContentTypes.Editors;
using OrchardCore.Deployment;
using OrchardCore.DisplayManagement;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.Recipes;
using OrchardCore.RemoteManagement;
using OrchardCore.Security.Permissions;
using OrchardCore.Templates.Deployment;
using OrchardCore.Templates.Endpoints.Management;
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

        services.AddScoped<IShapeBindingResolver, TemplatesShapeBindingResolver>();
        services.AddScoped<PreviewTemplatesProvider>();
        services.AddScoped<TemplatesManager>();
        services.AddScoped<TemplateOverridesManager>();

        // Builds the rows of the templates admin list, shared by the site and admin template lists.
        services.AddDisplayDriver<TemplateEntry, TemplateEntryDisplayDriver>();

        // Builds the editor of a template, shared by the site and admin templates.
        services.AddDisplayDriver<TemplateViewModel, TemplateDisplayDriver>();
        services.AddPermissionProvider<Permissions>();
        services.AddNavigationProvider<AdminMenu>();
        services.AddRecipeExecutionStep<TemplateStep>();
        services.AddSingleton<IRemoteManagementCapabilityProvider, TemplatesRemoteManagementCapabilityProvider>();

        // Template shortcuts in settings
        services.AddScoped<IContentPartDefinitionDisplayDriver, TemplateContentPartDefinitionDriver>();
        services.AddScoped<IContentTypeDefinitionDisplayDriver, TemplateContentTypeDefinitionDriver>();
        services.AddScoped<IContentTypePartDefinitionDisplayDriver, TemplateContentTypePartDefinitionDriver>();

        services.AddDeployment<AllTemplatesDeploymentSource, AllTemplatesDeploymentStep, AllTemplatesDeploymentStepDriver>();
        services.AddSingleton<IDeploymentStepDefinition>(new BooleanDeploymentStepDefinition<AllTemplatesDeploymentStep>(
            nameof(AllTemplatesDeploymentStep), "exportAsFiles", step => step.ExportAsFiles, (step, value) => step.ExportAsFiles = value));

        services.AddScoped<AdminTemplatesManager>();
        services.AddPermissionProvider<AdminTemplatesPermissions>();
    }

    public override void Configure(IApplicationBuilder app, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        routes.AddTemplateManagementEndpoints();
    }
}

[RequireFeatures("OrchardCore.Deployment")]
public sealed class ExportStartup : StartupBase
{
    public override void Configure(IApplicationBuilder app, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        routes.AddTemplateExportEndpoints();
    }
}

[Feature("OrchardCore.AdminTemplates")]
public sealed class AdminTemplatesStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<IShapeBindingResolver, AdminTemplatesShapeBindingResolver>();
        services.AddScoped<AdminPreviewTemplatesProvider>();
        services.AddNavigationProvider<AdminTemplatesAdminMenu>();
        services.AddRecipeExecutionStep<AdminTemplateStep>();
        services.AddDeployment<AllAdminTemplatesDeploymentSource, AllAdminTemplatesDeploymentStep, AllAdminTemplatesDeploymentStepDriver>();
        services.AddSingleton<IDeploymentStepDefinition>(new BooleanDeploymentStepDefinition<AllAdminTemplatesDeploymentStep>(
            nameof(AllAdminTemplatesDeploymentStep), "exportAsFiles", step => step.ExportAsFiles, (step, value) => step.ExportAsFiles = value));
    }
}

[Feature("OrchardCore.Templates.Assisted")]
public sealed class AssistedTemplatesStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        // Lists the templates of the active theme, and of other sources, to view and override them.
        services.AddScoped<ShapeTemplateFiles>();
        services.AddScoped<SourceTemplatesService>();
        services.AddScoped<ITemplateSource, ThemeTemplateSource>();
        services.AddScoped<ITemplateSource, FeatureTemplateSource>();
        services.AddScoped<ActiveThemes>();

        // The alternates of the templates, suggested by the providers, e.g. of the Shape Tracing feature for the content types.
        services.AddScoped<TemplateAlternatesService>();
        services.AddDisplayDriver<TemplateAlternateEntry, TemplateAlternateEntryDisplayDriver>();
        services.AddDisplayDriver<SourceTemplateEntry, SourceTemplateEntryDisplayDriver>();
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
