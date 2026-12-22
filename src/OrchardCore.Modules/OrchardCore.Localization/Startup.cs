using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.Admin.Models;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Liquid;
using OrchardCore.Localization.Drivers;
using OrchardCore.Localization.Endpoints;
using OrchardCore.Localization.Liquid.Filters;
using OrchardCore.Localization.Models;
using OrchardCore.Localization.Services;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.RemoteManagement;
using OrchardCore.Security.Permissions;
using OrchardCore.Settings.Deployment;

namespace OrchardCore.Localization;

/// <summary>
/// Represents a localization module entry point.
/// </summary>
public sealed class Startup : StartupBase
{
    public override int ConfigureOrder => -100;

    /// <inheritdocs />
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IRemoteManagementCapabilityProvider, LocalizationRemoteManagementCapabilityProvider>();
        services.AddSiteDisplayDriver<LocalizationSettingsDisplayDriver>();
        services.AddNavigationProvider<AdminMenu>();
        services.AddPermissionProvider<Permissions>();
        services.AddScoped<ILocalizationService, LocalizationService>();
        services.AddScoped<IJSLocalizer, LocalizationJSLocalizer>();

        services.AddPortableObjectLocalization(options => options.ResourcesPath = "Localization").
            AddDataAnnotationsPortableObjectLocalization();

        services.Replace(ServiceDescriptor.Singleton<ILocalizationFileLocationProvider, ModularPoFileLocationProvider>());

        // Translates the data strings with the default translations of the PO files, the Data Localization feature
        // adds the translations of the site.
        services.AddDataLocalization();

        services.AddLiquidFilter<TransliterateFilter>("transliterate");

        services.ConfigureOptions<LocalizationCookieOptionsSetup>();
        services.AddOptions<RequestLocalizationOptions>()
            .PostConfigure<IOptions<LocalizationCookieOptions>>((options, cookieOptions) =>
            {
                // Only the provider reading the visitor culture, derived providers use their own cookie,
                // e.g. the 'AdminCookieCultureProvider' added by the admin culture picker.
                foreach (var provider in options.RequestCultureProviders)
                {
                    if (provider is CookieRequestCultureProvider cultureProvider &&
                        provider.GetType() == typeof(CookieRequestCultureProvider))
                    {
                        cultureProvider.CookieName = cookieOptions.Value.Culture;
                    }
                }
            });
    }

    /// <inheritdocs />
    public override async ValueTask ConfigureAsync(IApplicationBuilder app, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        var localizationService = serviceProvider.GetService<ILocalizationService>();

        var defaultCulture = await localizationService.GetDefaultCultureAsync();
        var supportedCultures = await localizationService.GetSupportedCulturesAsync();

        var cultureOptions = serviceProvider.GetService<IOptions<CultureOptions>>().Value;
        var localizationOptions = serviceProvider.GetService<IOptions<RequestLocalizationOptions>>().Value;

        localizationOptions.CultureInfoUseUserOverride = !cultureOptions.IgnoreSystemSettings;
        localizationOptions.FallBackToParentUICultures = localizationOptions.FallBackToParentCultures = localizationService.FallBackToParentCultures;
        localizationOptions
            .SetDefaultCulture(defaultCulture)
            .AddSupportedCultures(supportedCultures)
            .AddSupportedUICultures(supportedCultures);

        app.UseRequestLocalization(localizationOptions);
        routes.AddLocalizationManagementEndpoints();
    }
}

[RequireFeatures("OrchardCore.Deployment")]
public sealed class LocalizationDeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddSiteSettingsPropertyDeploymentStep<LocalizationSettings, LocalizationDeploymentStartup>(S => S["Culture settings"], S => S["Exports the culture settings."]);
    }
}

[Feature("OrchardCore.Localization.ContentLanguageHeader")]
public sealed class ContentLanguageHeaderStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.Configure<RequestLocalizationOptions>(options => options.ApplyCurrentCultureToResponseHeaders = true);
    }
}

[Feature("OrchardCore.Localization.AdminCulturePicker")]
public sealed class CulturePickerStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDisplayDriver<Navbar, AdminCulturePickerNavbarDisplayDriver>();

        services.AddTransient<IConfigureOptions<RequestLocalizationOptions>, RequestLocalizationOptionsConfigurations>();
    }
}
