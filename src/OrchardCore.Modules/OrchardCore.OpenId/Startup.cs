using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using OpenIddict.Server.AspNetCore;
using OpenIddict.Server.DataProtection;
using OpenIddict.Validation;
using OpenIddict.Validation.AspNetCore;
using OpenIddict.Validation.DataProtection;
using OrchardCore.Admin;
using OrchardCore.BackgroundTasks;
using OrchardCore.Data.Migration;
using OrchardCore.Deployment;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Theming;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Builders;
using OrchardCore.Environment.Shell.Configuration;
using OrchardCore.Localization;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.OpenId.Configuration;
using OrchardCore.OpenId.Deployment;
using OrchardCore.OpenId.Drivers;
using OrchardCore.OpenId.Endpoints.Management;
using OrchardCore.OpenId.ViewModels;
using OrchardCore.OpenId.Handlers;
using OrchardCore.OpenId.Migrations;
using OrchardCore.OpenId.Recipes;
using OrchardCore.OpenId.Secrets.Drivers;
using OrchardCore.OpenId.Secrets.Services;
using OrchardCore.OpenId.Services;
using OrchardCore.OpenId.Services.Handlers;
using OrchardCore.OpenId.Settings;
using OrchardCore.OpenId.Tasks;
using OrchardCore.Recipes;
using OrchardCore.RemoteManagement;
using OrchardCore.RateLimits;
using OrchardCore.Secrets;
using OrchardCore.Security;
using OrchardCore.Security.Permissions;
using OrchardCore.Users;
using OpenIdSecretsMigrations = OrchardCore.OpenId.Secrets.Migrations;

namespace OrchardCore.OpenId;

public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        // Register the OpenIddict core services and the Orchard migrations, managers and default YesSql stores.
        // The default YesSql stores can be replaced by another database by referencing the corresponding
        // OpenIddict package (e.g OpenIddict.EntityFrameworkCore) and registering it in the options.
        services.AddOpenIddict()
            .AddCore(options =>
            {
                options.AddOrchardMigrations()
                       .UseOrchardManagers()
                       .UseYesSql();
            });

        services.AddPermissionProvider<Permissions>();
    }
}

[Feature(OpenIdConstants.Features.Client)]
public sealed class ClientStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddNavigationProvider<ClientAdminMenu>();
        services.AddScoped<IJSLocalizer, OpenIdJSLocalizer>();

        services.TryAddSingleton<IOpenIdClientService, OpenIdClientService>();

        // Note: the following services are registered using TryAddEnumerable to prevent duplicate registrations.
        services.AddSiteDisplayDriver<OpenIdClientSettingsDisplayDriver>();

        services.AddRecipeExecutionStep<OpenIdClientSettingsStep>();
        // Register the options initializers required by the OpenID Connect client handler.
        services.TryAddEnumerable(new[]
        {
            // Orchard-specific initializers:
            ServiceDescriptor.Singleton<IConfigureOptions<AuthenticationOptions>, OpenIdClientConfiguration>(),
            ServiceDescriptor.Singleton<IConfigureOptions<OpenIdConnectOptions>, OpenIdClientConfiguration>(),

            // Built-in initializers:
            ServiceDescriptor.Singleton<IPostConfigureOptions<OpenIdConnectOptions>, OpenIdConnectPostConfigureOptions>(),
        });
    }
}

[Feature(OpenIdConstants.Features.Client)]
[RequireFeatures("OrchardCore.Secrets")]
public sealed class ClientSecretsStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDisplayDriver<SecretMigration, OpenIdClientSecretMigrationDisplayDriver>();
    }
}

[Feature(OpenIdConstants.Features.Server)]
public sealed class ServerStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddNavigationProvider<ServerAdminMenu>();
        services.AddScoped<IThemeSelector, OpenIdThemeSelector>();

        services.AddOpenIddict()
            .AddServer(options =>
            {
                options.UseAspNetCore();
                options.UseDataProtection();
                options.AddEventHandler(PersistStoresHandler.Descriptor);
                options.AddEventHandler(PersistStoresHandler.RevocationDescriptor);
            });

        services.TryAddSingleton<IOpenIdServerService, OpenIdServerService>();

        services.AddDataMigration<DefaultScopesMigration>();
        services.AddDataMigration<PushedAuthorizationRequestsMigration>();

        services.AddDisplayDriver<OpenIdServerSettings, OpenIdServerSettingsDisplayDriver>();

        // Note: the following services are registered using TryAddEnumerable to prevent duplicate registrations.
        services.TryAddEnumerable(new[]
        {
            ServiceDescriptor.Scoped<IRoleRemovedEventHandler, OpenIdApplicationRoleRemovedEventHandler>(),
            ServiceDescriptor.Singleton<IBackgroundTask, OpenIdBackgroundTask>(),
        });

        services.AddRecipeExecutionStep<OpenIdServerSettingsStep>()
            .AddRecipeExecutionStep<OpenIdApplicationStep>()
            .AddRecipeExecutionStep<OpenIdScopeStep>();

        // Note: the OpenIddict ASP.NET host adds an authentication options initializer that takes care of
        // registering the server ASP.NET Core handler. Yet, it MUST NOT be registered at this stage
        // as it is lazily registered by OpenIdServerConfiguration only after checking the OpenID server
        // settings are valid and can be safely used in this tenant without causing runtime exceptions.
        // To prevent that, the initializer is manually removed from the services collection of the tenant.
        services.RemoveAll<IConfigureOptions<AuthenticationOptions>, OpenIddictServerAspNetCoreConfiguration>();

        services.TryAddEnumerable(new[]
        {
            ServiceDescriptor.Singleton<IConfigureOptions<AuthenticationOptions>, OpenIdServerConfiguration>(),
            ServiceDescriptor.Singleton<IConfigureOptions<OpenIddictServerOptions>, OpenIdServerConfiguration>(),
            ServiceDescriptor.Singleton<IConfigureOptions<OpenIddictServerAspNetCoreOptions>, OpenIdServerConfiguration>(),
            ServiceDescriptor.Singleton<IConfigureOptions<OpenIddictServerDataProtectionOptions>, OpenIdServerConfiguration>(),
        });
    }

    public override async ValueTask ConfigureAsync(IApplicationBuilder app, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        var settings = await GetServerSettingsAsync();
        if (settings == null)
        {
            return;
        }

        if (settings.AuthorizationEndpointPath.HasValue)
        {
            routes.MapAreaControllerRoute(
                name: "Access.Authorize",
                areaName: typeof(Startup).Namespace,
                pattern: settings.AuthorizationEndpointPath.Value,
                defaults: new { controller = "Access", action = "Authorize" }
            );
        }

        if (settings.LogoutEndpointPath.HasValue)
        {
            routes.MapAreaControllerRoute(
                name: "Access.Logout",
                areaName: typeof(Startup).Namespace,
                pattern: settings.LogoutEndpointPath.Value,
                defaults: new { controller = "Access", action = "Logout" }
            );
        }

        if (settings.TokenEndpointPath.HasValue)
        {
            routes.MapAreaControllerRoute(
                name: "Access.Token",
                areaName: typeof(Startup).Namespace,
                pattern: settings.TokenEndpointPath.Value,
                defaults: new { controller = "Access", action = "Token" }
            );
        }

        if (settings.EndUserVerificationEndpointPath.HasValue)
        {
            routes.MapAreaControllerRoute(
                name: "Access.Verify",
                areaName: typeof(Startup).Namespace,
                pattern: settings.EndUserVerificationEndpointPath.Value,
                defaults: new { controller = "Access", action = "Verify" }
            );
        }

        if (settings.UserinfoEndpointPath.HasValue)
        {
            routes.MapAreaControllerRoute(
                name: "UserInfo.Me",
                areaName: typeof(Startup).Namespace,
                pattern: settings.UserinfoEndpointPath.Value,
                defaults: new { controller = "UserInfo", action = "Me" }
            );
        }

        async Task<OpenIdServerSettings> GetServerSettingsAsync()
        {
            // Note: the OpenID server service is registered as a singleton service and thus can be
            // safely used with the non-scoped/root service provider available at this stage.
            var service = serviceProvider.GetRequiredService<IOpenIdServerService>();

            var configuration = await service.GetSettingsAsync();
            if ((await service.ValidateSettingsAsync(configuration)).Any(result => result != ValidationResult.Success))
            {
                return null;
            }

            return configuration;
        }
    }
}

[Feature(OpenIdConstants.Features.Secrets)]
public sealed class ServerSecretsStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDisplayDriver<OpenIdServerSettings, OpenIdSecretSettingsDisplayDriver>();
        services.AddSingleton<IPostConfigureOptions<OpenIddictServerOptions>, OpenIdSecretsOptionsConfiguration>();
        services.AddDataMigration<OpenIdSecretsMigrations>();
    }
}

[Feature(OpenIdConstants.Features.Server)]
[RequireFeatures("OrchardCore.RateLimits")]
public sealed class ServerRateLimitsStartup : StartupBase
{
    private const string TokenRouteName = "Access.Token";
    private const string VerificationRouteName = "Access.Verify";
    private const int VerificationPermitLimit = 30;

    public override void ConfigureServices(IServiceCollection services)
    {
        // Shares the budget of the login page, so it must use the same limit.
        var passwordAuthentication = RateLimitPartitionHelpers.CreateSlidingWindowPerIpPolicy(UserRateLimiterPolicyNames.PasswordAuthentication, 100);

        services.Configure<RateLimitsOptions>(options =>
        {
            options.AddRouteRateLimit(TokenRouteName, HttpMethods.Post, context =>
            {
                // Only the password grant checks user credentials. The other grants exchange codes, refresh tokens or client secrets
                // that can't be guessed, and they are often sent for many users by a single server, so they must not share this budget.
                // The token request is extracted by the OpenID server handler, which runs in the authentication middleware.
                var request = context.GetOpenIddictServerRequest();

                return request is null || request.IsPasswordGrantType()
                    ? passwordAuthentication(context)
                    : RateLimitPartition.GetNoLimiter(UserRateLimiterPolicyNames.PasswordAuthentication);
            });

            options.AddRouteRejectionHandler(TokenRouteName, OnTokenRequestRejectedAsync);

            // Limits guessing user codes, on the page that validates them as well as when submitting them.
            options.AddRouteRateLimit(VerificationRouteName, RateLimitPartitionHelpers.CreateSlidingWindowPerIpPolicy("OpenIdEndUserVerification", VerificationPermitLimit));
        });

        services.AddOpenIddict().AddServer(options =>
            options.AddEventHandler<OpenIddictServerEvents.ValidateDeviceAuthorizationRequestContext>(builder =>
                builder.UseSingletonHandler<DeviceAuthorizationRateLimitHandler>().SetOrder(int.MinValue + 100_000)));
    }

    private static async ValueTask OnTokenRequestRejectedAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        // Lets the OpenID server handler return an OAuth 2.0 error response, which token clients understand, instead of an empty response.
        if (context.HttpContext.GetOpenIddictServerRequest() is null)
        {
            return;
        }

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        }

        // The 'slow_down' error is defined by the device authorization grant, but it's the error that best describes a rejected request.
        // The error description is not localized as OAuth 2.0 only allows select US-ASCII characters in it.
        var properties = new AuthenticationProperties(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [OpenIddictServerAspNetCoreConstants.Properties.Error] = OpenIddictConstants.Errors.SlowDown,
            [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "Too many requests. Please retry later.",
        });

        await context.HttpContext.ForbidAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme, properties);
    }
}

[RequireFeatures("OrchardCore.Deployment", OpenIdConstants.Features.Server)]
public sealed class ServerDeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDeployment<OpenIdServerDeploymentSource, OpenIdServerDeploymentStep, OpenIdServerDeploymentStepDriver>();
        services.AddSingleton<IDeploymentStepDefinition>(new EmptyDeploymentStepDefinition<OpenIdServerDeploymentStep>(nameof(OpenIdServerDeploymentStep)));
    }
}

[Feature(OpenIdConstants.Features.Validation)]
public sealed class ValidationStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddNavigationProvider<ValidationAdminMenu>();

        services.AddOpenIddict()
            .AddValidation(options =>
            {
                options.UseAspNetCore();
                options.UseDataProtection();
                options.UseSystemNetHttp();
            });

        services.TryAddSingleton<IOpenIdValidationService, OpenIdValidationService>();

        // Note: the following services are registered using TryAddEnumerable to prevent duplicate registrations.
        services.AddDisplayDriver<OpenIdValidationSettings, OpenIdValidationSettingsDisplayDriver>();

        services.AddRecipeExecutionStep<OpenIdValidationSettingsStep>();

        // Note: the OpenIddict ASP.NET host adds an authentication options initializer that takes care of
        // registering the validation handler. Yet, it MUST NOT be registered at this stage as it is
        // lazily registered by OpenIdValidationConfiguration only after checking the OpenID validation
        // settings are valid and can be safely used in this tenant without causing runtime exceptions.
        // To prevent that, the initializer is manually removed from the services collection of the tenant.
        services.RemoveAll<IConfigureOptions<AuthenticationOptions>, OpenIddictValidationAspNetCoreConfiguration>();

        services.TryAddEnumerable(new[]
        {
            ServiceDescriptor.Singleton<IConfigureOptions<AuthenticationOptions>, OpenIdValidationConfiguration>(),
            ServiceDescriptor.Singleton<IConfigureOptions<ApiAuthorizationOptions>, OpenIdValidationConfiguration>(),
            ServiceDescriptor.Singleton<IConfigureOptions<OpenIddictValidationOptions>, OpenIdValidationConfiguration>(),
            ServiceDescriptor.Singleton<IConfigureOptions<OpenIddictValidationDataProtectionOptions>, OpenIdValidationConfiguration>(),
        });
    }
}

[RequireFeatures("OrchardCore.Deployment", OpenIdConstants.Features.Validation)]
public sealed class ValidationDeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDeployment<OpenIdValidationDeploymentSource, OpenIdValidationDeploymentStep, OpenIdValidationDeploymentStepDriver>();
        services.AddSingleton<IDeploymentStepDefinition>(new EmptyDeploymentStepDefinition<OpenIdValidationDeploymentStep>(nameof(OpenIdValidationDeploymentStep)));
    }
}

[Feature(OpenIdConstants.Features.Management)]
public sealed class ManagementStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddNavigationProvider<ManagementAdminMenu>();

        // Build the rows of the applications and scopes admin lists.
        services.AddDisplayDriver<OpenIdApplicationEntry, OpenIdApplicationDisplayDriver>();
        services.AddDisplayDriver<OpenIdScopeEntry, OpenIdScopeDisplayDriver>();

        services.AddSingleton<IRemoteManagementCapabilityProvider, OpenIdManagementCapabilityProvider>();

        // Build the editors of the applications and scopes.
        services.AddDisplayDriver<CreateOpenIdApplicationViewModel, CreateOpenIdApplicationDisplayDriver>();
        services.AddDisplayDriver<EditOpenIdApplicationViewModel, EditOpenIdApplicationDisplayDriver>();
        services.AddDisplayDriver<CreateOpenIdScopeViewModel, CreateOpenIdScopeDisplayDriver>();
        services.AddDisplayDriver<EditOpenIdScopeViewModel, EditOpenIdScopeDisplayDriver>();
    }

    public override void Configure(IApplicationBuilder app, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        routes.AddOpenIdDiscoveryEndpoints();
        routes.AddOpenIdApplicationManagementEndpoints();
        routes.AddOpenIdApplicationCredentialEndpoints();
        routes.AddOpenIdScopeManagementEndpoints();
    }
}

[Feature("OrchardCore.OpenId.RemoteManagement")]
public sealed class RemoteManagementStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddNavigationProvider<RemoteManagementAdminMenu>();
        services.AddScoped<RemoteManagementConfigurationService>();
        services.AddScoped<IRemoteManagementTenantConfigurationService, TenantRemoteManagementConfigurationService>();
        services.AddRecipeExecutionStep<RemoteManagementConfigurationStep>();
        services.AddDisplayDriver<RemoteManagementViewModel, RemoteManagementDisplayDriver>();
    }
}

[RequiredStartup]
public sealed class RemoteManagementFeatureEventHandlerStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<IFeatureEventHandler, RemoteManagementFeatureEventHandler>();
    }
}

internal static class OpenIdServiceCollectionExtensions
{
    public static IServiceCollection RemoveAll(this IServiceCollection services, Type serviceType, Type implementationType)
    {
        Debug.Assert(services != null, "The services collection shouldn't be null.");
        Debug.Assert(serviceType != null, "The service type shouldn't be null.");
        Debug.Assert(implementationType != null, "The implementation type shouldn't be null.");

        for (var index = services.Count - 1; index >= 0; index--)
        {
            var descriptor = services[index];
            if (descriptor.ServiceType == serviceType && descriptor.GetImplementationType() == implementationType)
            {
                services.RemoveAt(index);
            }
        }

        return services;
    }

    public static IServiceCollection RemoveAll<TService, TImplementation>(this IServiceCollection services)
        where TImplementation : TService
        => services.RemoveAll(typeof(TService), typeof(TImplementation));
}

[Feature("OrchardCore.OpenId.RemoteManagement.Cli")]
public sealed class RemoteManagementCliStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<IRemoteManagementCliConfigurationService, RemoteManagementCliConfigurationService>();
        services.AddScoped<IRemoteManagementClientProvisioningService, RemoteManagementClientProvisioningService>();
        services.AddRecipeExecutionStep<RemoteManagementCliConfigurationStep>();
        services.AddDisplayDriver<RemoteManagementCliViewModel, RemoteManagementCliDisplayDriver>();
    }
}

[Feature("OrchardCore.OpenId.RemoteManagement.Mcp")]
public sealed class RemoteManagementMcpStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<RemoteManagementMcpConfigurationService>();
        services.AddScoped<McpClientRegistrationService>();
        services.AddSingleton<McpClientRegistrationLimiter>();
        services.AddSingleton<McpServerOptionsCache>();
        services.AddScoped<IAuthorizationHandler, McpResourceAudienceAuthorizationHandler>();
        services.AddScoped<IAuthorizationHandler, McpClientApiAccessAuthorizationHandler>();
        services.AddOptions<RemoteManagementMcpOptions>().Configure<IShellConfiguration>((options, configuration) => configuration.GetSection("OpenId:Mcp").Bind(options));
        services.AddOpenIddict().AddServer(options =>
        {
            options.AddEventHandler<OpenIddictServerEvents.HandleConfigurationRequestContext>(builder =>
                builder.UseScopedHandler<McpRegistrationMetadataHandler>().SetOrder(int.MaxValue - 100_000));
            options.AddEventHandler<OpenIddictServerEvents.ValidateAuthorizationRequestContext>(builder =>
                builder.UseScopedHandler<McpAuthorizationRequestHandler>().SetOrder(OpenIddictServerHandlers.Authentication.ValidateResources.Descriptor.Order - 1_000));
            options.AddEventHandler<OpenIddictServerEvents.ValidateTokenRequestContext>(builder =>
                builder.UseScopedHandler<McpTokenRequestHandler>().SetOrder(OpenIddictServerHandlers.Exchange.ValidateResources.Descriptor.Order - 1_000));
            options.AddEventHandler<OpenIddictServerEvents.ProcessSignInContext>(builder =>
                builder.UseScopedHandler<McpTokenResourceHandler>().SetOrder(OpenIddictServerHandlers.PrepareAccessTokenPrincipal.Descriptor.Order - 1_000));
        });
        services.AddRecipeExecutionStep<RemoteManagementMcpConfigurationStep>();
        services.AddDisplayDriver<RemoteManagementMcpAuthenticationViewModel, RemoteManagementMcpAuthenticationDisplayDriver>();
        services.AddDisplayDriver<RemoteManagementMcpViewModel, RemoteManagementMcpClientDisplayDriver>();
    }
}
