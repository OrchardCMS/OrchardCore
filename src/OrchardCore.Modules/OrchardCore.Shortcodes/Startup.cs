using Fluid;
using Fluid.Values;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Admin;
using OrchardCore.Deployment;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Liquid;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.Recipes;
using OrchardCore.RemoteManagement;
using OrchardCore.Shortcodes.Endpoints.Management;
using OrchardCore.Security.Permissions;
using OrchardCore.Shortcodes.Deployment;
using OrchardCore.Shortcodes.Drivers;
using OrchardCore.Shortcodes.Providers;
using OrchardCore.Shortcodes.Recipes;
using OrchardCore.Shortcodes.Services;
using OrchardCore.Shortcodes.ViewModels;
using Sc = Shortcodes;

namespace OrchardCore.Shortcodes;

public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.Configure<TemplateOptionsBuilder>(o =>
        {
            o.ConfigureMemberAccess(strategy =>
            {
                strategy.Register<Sc.Context, object>((obj, name) => obj[name]);
            });

            o.AddValueConverter(x =>
            {
                return x switch
                {
                    // Prevent Context from being converted to an ArrayValue as it implements IEnumerable
                    Sc.Context c => ObjectValue.Create(c),
                    // Prevent Arguments from being converted to an ArrayValue as it implements IEnumerable
                    Sc.Arguments a => ObjectValue.Create(a),
                    _ => null,
                };
            });

            o.ConfigureMemberAccess(strategy => strategy.Register<Sc.Arguments, object>((obj, name) => obj.Named(name)));
        });

        services.AddScoped<IShortcodeService, ShortcodeService>();
        services.AddScoped<IShortcodeDescriptorManager, ShortcodeDescriptorManager>();
        services.AddScoped<IShortcodeDescriptorProvider, ShortcodeOptionsDescriptorProvider>();
        services.AddScoped<IShortcodeContextProvider, DefaultShortcodeContextProvider>();

        services.AddOptions<ShortcodeOptions>();
        services.AddScoped<Sc.IShortcodeProvider, OptionsShortcodeProvider>();
        services.AddDisplayDriver<ShortcodeDescriptor, ShortcodeDescriptorDisplayDriver>();
    }
}

[Feature("OrchardCore.Shortcodes.Templates")]
public sealed class ShortcodeTemplatesStartup : StartupBase
{
    // Register this first so the templates provide overrides for any code driven shortcodes.
    public override int Order => -10;

    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<ShortcodeTemplatesManager>();
        services.AddSingleton<IRemoteManagementCapabilityProvider, ShortcodeTemplatesRemoteManagementCapabilityProvider>();

        // Builds the rows of the shortcode templates admin list.
        services.AddDisplayDriver<ShortcodeTemplateEntry, ShortcodeTemplateEntryDisplayDriver>();

        // Builds the editor of the pages creating and editing a shortcode template.
        services.AddDisplayDriver<ShortcodeTemplateViewModel, ShortcodeTemplateDisplayDriver>();
        services.AddPermissionProvider<Permissions>();
        services.AddNavigationProvider<AdminMenu>();

        services.AddRecipeExecutionStep<ShortcodeTemplateStep>();

        services.AddScoped<Sc.IShortcodeProvider, TemplateShortcodeProvider>();
        services.AddScoped<IShortcodeDescriptorProvider, ShortcodeTemplatesDescriptorProvider>();

    }

    public override void Configure(IApplicationBuilder app, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        routes.AddShortcodeTemplateManagementEndpoints();
    }
}

[RequireFeatures("OrchardCore.Localization")]
public sealed class LocaleShortcodeProviderStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddShortcode<LocaleShortcodeProvider>("locale", d =>
        {
            d.DefaultValue = "[locale {language_code}] [/locale]";
            d.Hint = "Conditionally render content in the specified language";
            d.Usage =
@"[locale en]English Text[/locale][locale fr false]French Text[/locale]<br>
<table>
  <tr>
    <td>Args:</td>
    <td>lang, fallback</td>
  </tr>
</table>";
            d.Categories = ["Localization"];
        });
    }
}

[RequireFeatures("OrchardCore.Deployment", "OrchardCore.Shortcodes.Templates")]
public sealed class ShortcodeTemplatesDeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDeployment<AllShortcodeTemplatesDeploymentSource, AllShortcodeTemplatesDeploymentStep, AllShortcodeTemplatesDeploymentStepDriver>();
        services.AddSingleton<IDeploymentStepDefinition>(new EmptyDeploymentStepDefinition<AllShortcodeTemplatesDeploymentStep>(nameof(AllShortcodeTemplatesDeploymentStep)));
    }

    public override void Configure(IApplicationBuilder app, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        routes.AddShortcodeTemplateExportEndpoints();
    }
}
