using Fluid;
using Fluid.Values;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.Admin.Configuration;
using OrchardCore.Admin.Controllers;
using OrchardCore.Admin.Drivers;
using OrchardCore.Admin.Models;
using OrchardCore.Admin.QuickNavigation;
using OrchardCore.Admin.Services;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.DisplayManagement.Theming;
using OrchardCore.Environment.Shell.Configuration;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Liquid;
using OrchardCore.Modules;
using OrchardCore.Mvc.Core.Utilities;
using OrchardCore.Mvc.Routing;
using OrchardCore.Navigation;
using OrchardCore.Security.Permissions;
using OrchardCore.Settings.Deployment;
using OrchardCore.Settings;

namespace OrchardCore.Admin;

public sealed class Startup : StartupBase
{
    private readonly AdminOptions _adminOptions;
    private readonly IShellConfiguration _configuration;

    public Startup(IOptions<AdminOptions> adminOptions, IShellConfiguration configuration)
    {
        _adminOptions = adminOptions.Value;
        _configuration = configuration;
    }

    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddNavigation();
        services.AddSingleton<IQuickNavigationIndex, QuickNavigationIndex>();
        services.AddScoped<QuickNavigationSource, AdminMenuItemNavigationSource>();

        // The filters are resolved from the container instead of being activated by reflection on each request.
        services.AddTransient<AdminFilter>();
        services.AddTransient<AdminMenuFilter>();
        services.Configure<MvcOptions>((options) =>
        {
            options.Filters.AddService<AdminFilter>();
            options.Filters.AddService<AdminMenuFilter>();

            // Ordered to be called before any global filter.
            options.Filters.Add<AdminZoneFilter>(-1000);
        });

        services.AddTransient<IAreaControllerRouteMapper, AdminAreaControllerRouteMapper>();
        services.AddPermissionProvider<Permissions>();
        services.AddScoped<IThemeSelector, AdminThemeSelector>();
        services.AddScoped<IAdminThemeService, AdminThemeService>();
        services.AddScoped<ISiteSettingsSectionProvider, AdminSettingsSectionProvider>();
        services.AddSiteDisplayDriver<AdminSiteSettingsDisplayDriver>();
        services.AddPermissionProvider<PermissionsAdminSettings>();
        services.AddNavigationProvider<AdminMenu>();
        services.AddSingleton<IPageRouteModelProvider, AdminPageRouteModelProvider>();
        services.AddDisplayDriver<Navbar, VisitSiteNavbarDisplayDriver>();
        services.AddDisplayDriver<Navbar, QuickNavigationNavbarDisplayDriver>();
        services.AddResourceConfiguration<ResourceManagementOptionsConfiguration>();
        services.AddShapeTableProvider<AdminDashboardShapeTableProvider>();
        services.AddShapeTableProvider<AdminListShapeTableProvider>();
        services.AddScoped<AdminListBuilder>();
        services.AddScoped<AdminListRowBuilder>();
        services.AddScoped(typeof(IAdminListItemDisplayManager<>), typeof(DefaultAdminListItemDisplayManager<>));
        services.AddScoped<AdminListLayoutResolver>();
        services.AddScoped<IAdminListColumnsBuilder, DefaultAdminListColumnsBuilder>();
        services.ConfigureOptions<AdminCookieOptionsSetup>();
        services.AddScoped<AdminListLayoutPreference>();

        // The 'OrchardCore_Admin' section is deprecated and will be removed in a future major version, use 'Admin' instead.
        services.Configure<AdminOptions>(_configuration.GetSectionCompat("Admin", "OrchardCore_Admin"));

        // The tenant configuration is bound first, then the site settings override it, so the monitor exposes
        // the effective defaults. The signal-backed change token refreshes it when the settings are saved.
        services.Configure<AdminListOptions>(_configuration.GetSection("Admin:List"))
            .AddTransient<IConfigureOptions<AdminListOptions>, AdminListOptionsConfiguration>()
            .AddSignalOptionsChangeTokenSource<AdminListOptions>();

        services.AddTransient<IConfigureOptions<NotifierOptions>, NotifierOptionsConfiguration>()
            .AddSignalOptionsChangeTokenSource<NotifierOptions>();
    }

    public override void Configure(IApplicationBuilder builder, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        routes.MapAreaControllerRoute(
            name: "Admin",
            areaName: "OrchardCore.Admin",
            pattern: _adminOptions.AdminUrlPrefix,
            defaults: new { controller = typeof(AdminController).ControllerName(), action = nameof(AdminController.Index) }
        );
    }
}

public sealed class AdminPagesStartup : StartupBase
{
    public override int Order
        => OrchardCoreConstants.ConfigureOrder.AdminPages;

    public override void ConfigureServices(IServiceCollection services)
    {
        services.Configure<RazorPagesOptions>((options) =>
        {
            var adminOptions = ShellScope.Services.GetRequiredService<IOptions<AdminOptions>>().Value;
            options.Conventions.Add(new AdminPageRouteModelConvention(adminOptions.AdminUrlPrefix));
        });
    }
}

[RequireFeatures("OrchardCore.Deployment")]
public sealed class DeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddSiteSettingsPropertyDeploymentStep<AdminSettings, DeploymentStartup>(S => S["Admin settings"], S => S["Exports the admin settings."]);
    }
}

[RequireFeatures("OrchardCore.Liquid")]
public sealed class LiquidStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.Configure<TemplateOptionsBuilder>(o =>
        {
            o.WithGlobalValue(nameof(Navbar), FunctionValue.Create(async (args, ctx) =>
            {
                if (ctx is LiquidTemplateContext context)
                {
                    var displayManager = context.Services.GetRequiredService<IDisplayManager<Navbar>>();
                    var updateModelAccessor = context.Services.GetRequiredService<IUpdateModelAccessor>();

                    var shape = await displayManager.BuildDisplayAsync(updateModelAccessor.ModelUpdater);

                    return FluidValue.Create(shape, ctx.Options);
                }

                return NilValue.Instance;
            }));
        });
    }
}
