using System.Net.Mime;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using OrchardCore.Admin;
using OrchardCore.AuditTrail.Services.Models;
using OrchardCore.Deployment;
using OrchardCore.DisplayManagement;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Configuration;
using OrchardCore.Environment.Shell.Distributed;
using OrchardCore.Modules;
using OrchardCore.Modules.FileProviders;
using OrchardCore.Navigation;
using OrchardCore.Recipes;
using OrchardCore.RemoteManagement;
using OrchardCore.Security.Permissions;
using OrchardCore.Setup;
using OrchardCore.Tenants.AuditTrail;
using OrchardCore.Tenants.Deployment;
using OrchardCore.Tenants.Recipes;
using OrchardCore.Tenants.Services;
using OrchardCore.Tenants.Endpoints.Management;
using OrchardCore.Tenants.ViewModels;
using OrchardCore.Tenants.Drivers;
using OrchardCore.DisplayManagement.Handlers;

namespace OrchardCore.Tenants;

public sealed class Startup : StartupBase
{
    private readonly IShellConfiguration _shellConfiguration;

    public Startup(IShellConfiguration shellConfiguration)
    {
        _shellConfiguration = shellConfiguration;
    }

    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddNavigationProvider<AdminMenu>();
        services.AddPermissionProvider<Permissions>();
        services.AddScoped<TenantDatabasePatternResolver>();
        services.AddScoped<ITenantValidator, TenantValidator>();
        services.AddShapeTableProvider<TenantShapeTableProvider>();
        services.AddSetup();
        services.AddTenantSetupDiagnostics();
        services.AddSingleton<IRemoteManagementCapabilityProvider, TenantRemoteManagementCapabilityProvider>();

        // Builds the rows of the tenants admin list. It belongs to this feature, not to the feature
        // profiles one: without it the rows of the list render empty.
        services.AddDisplayDriver<ShellSettingsEntry, ShellSettingsEntryDisplayDriver>();

        // Builds the editor of a tenant, shared by the create and edit pages.
        services.AddDisplayDriver<EditTenantViewModel, EditTenantDisplayDriver>();

        // The 'OrchardCore_Tenants' section is deprecated and will be removed in a future major version, use 'Tenants' instead.
        services.Configure<TenantsOptions>(_shellConfiguration.GetSectionCompat("Tenants", "OrchardCore_Tenants"));

    }

    public override void Configure(IApplicationBuilder app, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        routes.AddTenantManagementEndpoints();
        routes.AddTenantSetupDiagnosticsEndpoints();
    }
}

[Feature("OrchardCore.Tenants.FileProvider")]
public sealed class FileProviderStartup : StartupBase
{
    /// <summary>
    /// The path in the tenant's App_Data folder containing the files.
    /// </summary>
    private const string AssetsPath = "wwwroot";

    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<ITenantFileProvider>(serviceProvider =>
        {
            var shellOptions = serviceProvider.GetRequiredService<IOptions<ShellOptions>>();
            var shellSettings = serviceProvider.GetRequiredService<ShellSettings>();

            var contentRoot = GetContentRoot(shellOptions.Value, shellSettings);

            if (!Directory.Exists(contentRoot))
            {
                Directory.CreateDirectory(contentRoot);
            }
            return new TenantFileProvider(contentRoot);
        });

        services.AddSingleton<IStaticFileProvider>(serviceProvider =>
        {
            return serviceProvider.GetRequiredService<ITenantFileProvider>();
        });
    }

    public override void Configure(IApplicationBuilder app, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        var tenantFileProvider = serviceProvider.GetRequiredService<ITenantFileProvider>();

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = tenantFileProvider,
            DefaultContentType = MediaTypeNames.Application.Octet,
            ServeUnknownFileTypes = true,

            // Cache the tenant static files for 30 days.
            OnPrepareResponse = ctx =>
            {
                ctx.Context.Response.Headers[HeaderNames.CacheControl] = $"public, max-age={TimeSpan.FromDays(30).TotalSeconds}, s-max-age={TimeSpan.FromDays(365.25).TotalSeconds}";
            },
        });
    }

    private static string GetContentRoot(ShellOptions shellOptions, ShellSettings shellSettings) =>
        Path.Combine(shellOptions.ShellsApplicationDataPath, shellOptions.ShellsContainerName, shellSettings.Name, AssetsPath);
}

[Feature("OrchardCore.Tenants.Distributed")]
public sealed class DistributedStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<DistributedShellMarkerService>();
    }
}

[Feature("OrchardCore.Tenants.FeatureProfiles")]
public sealed class FeatureProfilesStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddNavigationProvider<FeatureProfilesAdminMenu>();
        services.AddPermissionProvider<Permissions>();
        services.AddScoped<FeatureProfilesManager>();
        services.AddSingleton<IRemoteManagementCapabilityProvider, FeatureProfilesRemoteManagementCapabilityProvider>();

        // Builds the rows of the feature profiles admin list.
        services.AddDisplayDriver<FeatureProfileEntry, FeatureProfileEntryDisplayDriver>();

        // Builds the editor of a feature profile.
        services.AddDisplayDriver<FeatureProfileViewModel, FeatureProfileDisplayDriver>();
        services.AddScoped<IFeatureProfilesService, FeatureProfilesService>();
        services.AddScoped<IFeatureProfilesSchemaService, FeatureProfilesSchemaService>();
        services.AddShapeTableProvider<TenantFeatureProfileShapeTableProvider>();

        services.AddRecipeExecutionStep<FeatureProfilesStep>();

    }

    public override void Configure(IApplicationBuilder app, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
        => routes.AddFeatureProfileManagementEndpoints();
}

[RequireFeatures("OrchardCore.Deployment", "OrchardCore.Tenants.FeatureProfiles")]
public sealed class FeatureProfilesDeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDeployment<AllFeatureProfilesDeploymentSource, AllFeatureProfilesDeploymentStep, AllFeatureProfilesDeploymentStepDriver>();
        services.AddSingleton<IDeploymentStepDefinition>(new EmptyDeploymentStepDefinition<AllFeatureProfilesDeploymentStep>(nameof(AllFeatureProfilesDeploymentStep)));
    }
}

[RequireFeatures("OrchardCore.AuditTrail")]
public sealed class AuditTrailStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IConfigureOptions<AuditTrailOptions>, TenantRemoteManagementAuditTrailEventConfiguration>();
    }
}

[RequireFeatures("OrchardCore.Features")]
public sealed class TenantFeatureProfilesStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddShapeTableProvider<TenantFeatureShapeTableProvider>();
    }
}
