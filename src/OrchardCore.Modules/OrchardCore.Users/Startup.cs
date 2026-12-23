using System.Security.Claims;
using Fluid;
using Fluid.Values;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.Admin.Models;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.Data;
using OrchardCore.Data.Migration;
using OrchardCore.Deployment;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Theming;
using OrchardCore.Environment.Commands;
using OrchardCore.Environment.Options;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Configuration;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Liquid;
using OrchardCore.Localization.Data;
using OrchardCore.Modules;
using OrchardCore.RemoteManagement;
using OrchardCore.Mvc.Core.Utilities;
using OrchardCore.Navigation;
using OrchardCore.RateLimits;
using OrchardCore.Recipes;
using OrchardCore.Recipes.Services;
using OrchardCore.Security;
using OrchardCore.Security.Permissions;
using OrchardCore.Settings.Deployment;
using OrchardCore.Setup.Events;
using OrchardCore.Users.Commands;
using OrchardCore.Users.Controllers;
using OrchardCore.Users.Endpoints.Management;
using OrchardCore.Users.Core.Services;
using OrchardCore.Users.DataMigrations;
using OrchardCore.Users.Deployment;
using OrchardCore.Users.Drivers;
using OrchardCore.Users.Events;
using OrchardCore.Users.Handlers;
using OrchardCore.Users.Indexes;
using OrchardCore.Users.Liquid;
using OrchardCore.Users.Models;
using OrchardCore.Users.Recipes;
using OrchardCore.Users.Services;
using OrchardCore.Users.ViewModels;
using YesSql.Filters.Query;

namespace OrchardCore.Users;

public sealed class Startup : StartupBase
{
    private static readonly string s_accountControllerName = typeof(AccountController).ControllerName();
    private static readonly string s_emailConfirmationControllerName = typeof(EmailConfirmationController).ControllerName();

    // Long enough to read the confirmation notice and request a new email again once the resend cooldown is over.
    private static readonly TimeSpan s_emailConfirmationCookieLifetime = TimeSpan.FromMinutes(10);

    private UserOptions _userOptions;

    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IRemoteManagementCapabilityProvider, UserRemoteManagementCapabilityProvider>();
        services.AddShapeTableProvider<UserDisplayNameShapeTableProvider>();

        services.AddDataMigration<ExternalAuthenticationMigrations>();

        services.Configure<UserOptions>(userOptions =>
        {
            var configuration = ShellScope.Services.GetRequiredService<IShellConfiguration>();

            // The 'OrchardCore_Users' section is deprecated and will be removed in a future major version, use 'Users' instead.
            configuration.GetSectionCompat("Users", "OrchardCore_Users").Bind(userOptions);
        });

        // Add ILookupNormalizer as Singleton because it is needed by UserIndexProvider
        services.TryAddSingleton<ILookupNormalizer, UpperInvariantLookupNormalizer>();

        // Add the default token providers used to generate tokens for an admin to change user's password.
        services.AddIdentity<IUser, IRole>()
            .AddTokenProvider<DataProtectorTokenProvider<IUser>>(TokenOptions.DefaultProvider);

        services.ConfigureOptions<UsersCookieOptionsSetup>();
        services.ConfigureCookieName(IdentityConstants.ApplicationScheme, cookieNames => cookieNames.Authentication);
        services.ConfigureCookieName(IdentityConstants.ExternalScheme, cookieNames => cookieNames.ExternalAuthentication);
        services.ConfigureCookieName(IdentityConstants.TwoFactorUserIdScheme, cookieNames => cookieNames.TwoFactorUserId);
        services.ConfigureCookieName(IdentityConstants.TwoFactorRememberMeScheme, cookieNames => cookieNames.TwoFactorRememberMe);

        // Configure token provider for email confirmation.
        services.AddTransient<IConfigureOptions<IdentityOptions>, EmailConfirmationIdentityOptionsConfigurations>()
            .AddTransient<EmailConfirmationTokenProvider>()
            .AddOptions<EmailConfirmationTokenProviderOptions>();

        services.AddTransient<IConfigureOptions<IdentityOptions>, IdentityOptionsConfigurations>();
        // Configure the authentication options to use the application cookie scheme as the default sign-out handler.
        // This is required for security modules like the OpenID module (that uses SignOutAsync()) to work correctly.
        services.AddAuthentication(options => options.DefaultSignOutScheme = IdentityConstants.ApplicationScheme);

        // A short-lived cookie that identifies a user who passed the password check but hasn't confirmed their email yet,
        // so that they can request a new confirmation email. Like the 'Identity.TwoFactorUserId' cookie, it doesn't sign the user in.
        services.AddAuthentication()
            .AddCookie(UserConstants.EmailConfirmationAuthenticationScheme, options =>
            {
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.ExpireTimeSpan = s_emailConfirmationCookieLifetime;
                options.SlidingExpiration = false;
            });

        services.ConfigureCookieName(UserConstants.EmailConfirmationAuthenticationScheme, cookieNames => cookieNames.EmailConfirmation);

        services.AddUsers();

        services.ConfigureApplicationCookie(options =>
        {
            var userOptions = ShellScope.Services.GetRequiredService<IOptions<UserOptions>>();

            // Don't set the cookie builder 'Path' so that it uses the 'IAuthenticationFeature' value
            // set by the pipeline and coming from the request 'PathBase' which already ends with the
            // tenant prefix but may also start by a path related e.g to a virtual folder.

            options.LoginPath = "/" + userOptions.Value.LoginPath;
            options.LogoutPath = "/" + userOptions.Value.LogoffPath;
            options.AccessDeniedPath = "/Error/403";
        });

        services.AddTransient<IPostConfigureOptions<SecurityStampValidatorOptions>, ConfigureSecurityStampOptions>();
        services.AddDataMigration<Migrations>();

        services.AddScoped<IUserClaimsProvider, EmailClaimsProvider>();
        services.AddSingleton<IUserIdGenerator, DefaultUserIdGenerator>();

        services.AddScoped<IMembershipService, MembershipService>();
        services.AddScoped<ISetupEventHandler, SetupEventHandler>();
        services.AddScoped<ICommandHandler, UserCommands>();
        services.AddScoped<IExternalLoginEventHandler, ScriptExternalLoginEventHandler>();

        services.AddPermissionProvider<Permissions>();
        services.AddNavigationProvider<AdminMenu>();

        services.AddSiteDisplayDriver<LoginSettingsDisplayDriver>();

        services.AddDisplayDriver<User, UserDisplayDriver>();
        services.AddDisplayDriver<User, UserInformationDisplayDriver>();
        services.AddDisplayDriver<User, UserButtonsDisplayDriver>();

        // Builds the editor of the new password of a user.
        services.AddDisplayDriver<EditPasswordViewModel, EditPasswordDisplayDriver>();
        services.AddScoped<IRecipeEnvironmentProvider, RecipeEnvironmentSuperUserProvider>();

        services.AddScoped<IUsersAdminListQueryService, DefaultUsersAdminListQueryService>();

        services.AddDisplayDriver<UserIndexOptions, UserOptionsDisplayDriver>();

        services.AddSingleton<IUsersAdminListFilterParser>(sp =>
        {
            var filterProviders = sp.GetServices<IUsersAdminListFilterProvider>();
            var builder = new QueryEngineBuilder<User>();
            foreach (var provider in filterProviders)
            {
                provider.Build(builder);
            }

            var parser = builder.Build();

            return new DefaultUsersAdminListFilterParser(parser);
        });

        services.AddTransient<IUsersAdminListFilterProvider, DefaultUsersAdminListFilterProvider>();
        services.AddResourceConfiguration<UserOptionsConfiguration>();
        services.AddDisplayDriver<Navbar, UserMenuNavbarDisplayDriver>();
        services.AddDisplayDriver<UserMenu, UserMenuDisplayDriver>();
        services.AddShapeTableProvider<UserMenuShapeTableProvider>();
        services.AddShapeTableProvider<AdminDashboardShapeTableProvider>();

        services.AddRecipeExecutionStep<UsersStep>();

        services.AddScoped<CustomUserSettingsService>();
        services.AddRecipeExecutionStep<CustomUserSettingsStep>();
        services.AddDisplayDriver<LoginForm, LoginFormDisplayDriver>();
        services.AddScoped<ILoginFormEvent, EmailConfirmationLoginFormEvent>();
        services.AddScoped<ILoginFormEvent, DisabledUserLoginFormEvent>();

    }

    public override void Configure(IApplicationBuilder builder, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        _userOptions ??= serviceProvider.GetRequiredService<IOptions<UserOptions>>().Value;

        routes.MapAreaControllerRoute(
            name: "Login",
            areaName: UserConstants.Features.Users,
            pattern: _userOptions.LoginPath,
            defaults: new
            {
                controller = s_accountControllerName,
                action = nameof(AccountController.Login),
            }
        );

        routes.MapAreaControllerRoute(
            name: "ChangePassword",
            areaName: UserConstants.Features.Users,
            pattern: _userOptions.ChangePasswordUrl,
            defaults: new
            {
                controller = s_accountControllerName,
                action = nameof(AccountController.ChangePassword),
            }
        );

        routes.MapAreaControllerRoute(
            name: "ChangePasswordConfirmation",
            areaName: UserConstants.Features.Users,
            pattern: _userOptions.ChangePasswordConfirmationUrl,
            defaults: new
            {
                controller = s_accountControllerName,
                action = nameof(AccountController.ChangePasswordConfirmation),
            }
        );

        routes.MapAreaControllerRoute(
            name: "UsersLogOff",
            areaName: UserConstants.Features.Users,
            pattern: _userOptions.LogoffPath,
            defaults: new
            {
                controller = s_accountControllerName,
                action = nameof(AccountController.LogOff),
            }
        );

        routes.MapAreaControllerRoute(
            name: "ConfirmEmail",
            areaName: UserConstants.Features.Users,
            pattern: "ConfirmEmail",
            defaults: new
            {
                controller = s_emailConfirmationControllerName,
                action = nameof(EmailConfirmationController.ConfirmEmail),
            }
        );

        routes.MapAreaControllerRoute(
            name: "ConfirmEmailSent",
            areaName: UserConstants.Features.Users,
            pattern: "ConfirmEmailSent",
            defaults: new
            {
                controller = s_emailConfirmationControllerName,
                action = nameof(EmailConfirmationController.ConfirmEmailSent),
            }
        );

        routes.AddUserManagementEndpoints();
        routes.MapAreaControllerRoute(
            name: RateLimitRouteNames.ResendEmailConfirmation,
            areaName: UserConstants.Features.Users,
            pattern: "ResendEmailConfirmation",
            defaults: new
            {
                controller = s_emailConfirmationControllerName,
                action = nameof(EmailConfirmationController.ResendEmailConfirmation),
            }
        );

        builder.UseAuthorization();
    }

}

[RequireFeatures("OrchardCore.RateLimits")]
public sealed class RateLimitsStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.Configure<RateLimitsOptions>(options =>
        {
            // Users who sign in are anonymous, so these attempts can only be counted per IP address. The limit leaves room for
            // the many users of an office who share an IP address, as the account lockout already protects each account.
            options.AddRouteRateLimit(RateLimitRouteNames.Login, HttpMethods.Post, RateLimitPartitionHelpers.CreateSlidingWindowPerIpPolicy(UserRateLimiterPolicyNames.PasswordAuthentication, 100));
            options.AddRouteRateLimit(RateLimitRouteNames.ResendEmailConfirmation, HttpMethods.Post, RateLimitPartitionHelpers.CreateFixedWindowPolicy(UserRateLimiterPolicyNames.EmailConfirmation, 2, TimeSpan.FromMinutes(1), RateLimitPartitionKeys.GetEmailConfirmationUser));
        });
    }
}

[Feature(UserConstants.Features.ExternalAuthentication)]
public sealed class ExternalAuthenticationStartup : StartupBase
{
    private static readonly string s_accountControllerName = typeof(AccountController).ControllerName();

    private UserOptions _userOptions;

    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<ILoginFormEvent, ExternalLoginFormEvents>();
        services.AddNavigationProvider<RegistrationAdminMenu>();
        services.AddDisplayDriver<UserMenu, ExternalAuthenticationUserMenuDisplayDriver>();
        services.AddSiteDisplayDriver<ExternalRegistrationSettingsDisplayDriver>();
        services.AddSiteDisplayDriver<ExternalLoginSettingsDisplayDriver>();
        services.AddSignalOptionsChangeTokenSource<ExternalLoginOptions>();
        services.AddTransient<IConfigureOptions<ExternalLoginOptions>, ExternalLoginOptionsConfigurations>();
    }

    public override void Configure(IApplicationBuilder builder, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        _userOptions ??= serviceProvider.GetRequiredService<IOptions<UserOptions>>().Value;

        routes.MapAreaControllerRoute(
            name: "ExternalLogins",
            areaName: UserConstants.Features.Users,
            pattern: _userOptions.ExternalLoginsUrl,
            defaults: new
            {
                controller = s_accountControllerName,
                action = nameof(ExternalAuthenticationsController.ExternalLogins),
            }
        );
    }
}

[Feature(UserConstants.Features.ExternalAuthentication)]
[RequireFeatures("OrchardCore.Deployment")]
public sealed class ExternalAuthenticationDeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddSiteSettingsPropertyDeploymentStep<ExternalRegistrationSettings, ExternalAuthenticationDeploymentStartup>(S => S["External registration settings"], S => S["Exports the external registration settings."]);
        services.AddSiteSettingsPropertyDeploymentStep<ExternalLoginSettings, ExternalAuthenticationDeploymentStartup>(S => S["External login settings"], S => S["Exports the external login settings."]);
    }
}

[Feature(UserConstants.Features.ExternalAuthentication)]
[RequireFeatures("OrchardCore.RateLimits")]
public sealed class ExternalAuthenticationRateLimitsStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.Configure<RateLimitsOptions>(options =>
        {
            // These limits share the budgets of the registration and login pages, so they must use the same values.
            options.AddRouteRateLimit(RateLimitRouteNames.RegisterExternalLogin, HttpMethods.Post, RateLimitPartitionHelpers.CreateSlidingWindowPerIpPolicy(UserRateLimiterPolicyNames.UserRegistration, 20));
            options.AddRouteRateLimit(RateLimitRouteNames.LinkExternalLogin, HttpMethods.Post, RateLimitPartitionHelpers.CreateSlidingWindowPerIpPolicy(UserRateLimiterPolicyNames.PasswordAuthentication, 100));
        });
    }
}

[RequireFeatures("OrchardCore.Email")]
public sealed class EmailStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<UserEmailService>();
        services.AddScoped<IRegistrationFormEvents, EmailConfirmationRegistrationFormEvents>();
    }
}

[RequireFeatures("OrchardCore.Admin")]
public sealed class AdminStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<IThemeSelector, UsersThemeSelector>();
    }
}

[RequireFeatures("OrchardCore.Roles")]
public sealed class RolesStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<IRoleRemovedEventHandler, UserRoleRemovedEventHandler>();
        services.AddScoped<IRoleUpdatedEventHandler, UserRoleUpdatedEventHandler>();
        services.AddIndexProvider<UserByRoleNameIndexProvider>();
        services.AddDisplayDriver<User, UserRoleDisplayDriver>();
        services.AddScoped<IAuthorizationHandler, RoleAuthorizationHandler>();
        services.AddPermissionProvider<UserRolePermissions>();
        services.AddSingleton<IUsersAdminListFilterProvider, RolesAdminListFilterProvider>();
    }
}

[RequireFeatures("OrchardCore.Liquid")]
public sealed class LiquidStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.Configure<TemplateOptionsBuilder>(o =>
        {
            o.AddFilter("has_claim", UserFilters.HasClaim);
            o.AddFilter("user_id", UserFilters.UserId);

            o.WithGlobalValue("User", ObjectValue.Create(new LiquidUserAccessor()));
            o.ConfigureMemberAccess(strategy =>
            {
                strategy.Register<LiquidUserAccessor, FluidValue>((obj, name, ctx) =>
                {
                    var user = ((LiquidTemplateContext)ctx).Services.GetRequiredService<IHttpContextAccessor>().HttpContext?.User;
                    if (user != null)
                    {
                        return name switch
                        {
                            nameof(ClaimsPrincipal.Identity) => ObjectValue.Create(user.Identity),
                            _ => NilValue.Instance,
                        };
                    }

                    return NilValue.Instance;
                });

                strategy.Register<User, FluidValue>((user, name, context) =>
                {
                    return name switch
                    {
                        nameof(User.UserId) => StringValue.Create(user.UserId ?? string.Empty),
                        nameof(User.UserName) => StringValue.Create(user.UserName ?? string.Empty),
                        nameof(User.NormalizedUserName) => StringValue.Create(user.NormalizedUserName ?? string.Empty),
                        nameof(User.Email) => StringValue.Create(user.Email ?? string.Empty),
                        nameof(User.NormalizedEmail) => StringValue.Create(user.NormalizedEmail ?? string.Empty),
                        nameof(User.EmailConfirmed) => user.EmailConfirmed ? BooleanValue.True : BooleanValue.False,
                        nameof(User.IsEnabled) => user.IsEnabled ? BooleanValue.True : BooleanValue.False,
                        nameof(User.RoleNames) => ArrayValue.Create(user.RoleNames.Select(x => StringValue.Create(x)).ToArray()),
                        nameof(User.Properties) => ObjectValue.Create(user.Properties),
                        _ => NilValue.Instance,
                    };
                });
            });
        })
       .AddLiquidFilter<UsersByIdFilter>("users_by_id")
       .AddLiquidFilter<UsersByNameFilter>("users_by_name")
       .AddLiquidFilter<HasPermissionFilter>("has_permission")
       .AddLiquidFilter<IsInRoleFilter>("is_in_role")
       .AddLiquidFilter<UserEmailFilter>("user_email");
    }
}

[RequireFeatures("OrchardCore.Deployment")]
public sealed class LoginDeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddSiteSettingsPropertyDeploymentStep<LoginSettings, LoginDeploymentStartup>(S => S["Login settings"], S => S["Exports the Login settings."]);
    }
}

[Feature("OrchardCore.Users.ChangeEmail")]
public sealed class ChangeEmailStartup : StartupBase
{
    private const string ChangeEmailPath = "ChangeEmail";
    private const string ChangeEmailConfirmationPath = "ChangeEmailConfirmation";
    private const string ChangeEmailControllerName = "ChangeEmail";

    public override void Configure(IApplicationBuilder app, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        routes.MapAreaControllerRoute(
            name: "ChangeEmail",
            areaName: UserConstants.Features.Users,
            pattern: ChangeEmailPath,
            defaults: new
            {
                controller = ChangeEmailControllerName,
                action = nameof(ChangeEmailController.Index),
            }
        );

        routes.MapAreaControllerRoute(
            name: "ChangeEmailConfirmation",
            areaName: UserConstants.Features.Users,
            pattern: ChangeEmailConfirmationPath,
            defaults: new
            {
                controller = ChangeEmailControllerName,
                action = nameof(ChangeEmailController.ChangeEmailConfirmation),
            }
        );
    }

    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IConfigureOptions<IdentityOptions>, ChangeEmailIdentityOptionsConfigurations>()
            .AddTransient<ChangeEmailTokenProvider>()
            .AddOptions<ChangeEmailTokenProviderOptions>();

        services.AddSiteDisplayDriver<ChangeEmailSettingsDisplayDriver>();
        services.AddNavigationProvider<ChangeEmailAdminMenu>();
        services.AddDisplayDriver<UserMenu, ChangeEmailUserMenuDisplayDriver>();
    }
}

[Feature("OrchardCore.Users.ChangeEmail")]
[RequireFeatures("OrchardCore.Deployment")]
public sealed class ChangeEmailDeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddSiteSettingsPropertyDeploymentStep<ChangeEmailSettings, ChangeEmailDeploymentStartup>(S => S["Change email settings"], S => S["Exports the Change Email settings."]);
    }
}

[Feature(UserConstants.Features.UserRegistration)]
public sealed class RegistrationStartup : StartupBase
{
    private const string RegisterPath = nameof(RegistrationController.Register);
    private const string ConfirmEmailSent = nameof(EmailConfirmationController.ConfirmEmailSent);
    private const string RegistrationPending = nameof(RegistrationController.RegistrationPending);
    private const string RegistrationControllerName = "Registration";

    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDisplayDriver<User, UserRegistrationAdminDisplayDriver>();
        services.AddSiteDisplayDriver<RegistrationSettingsDisplayDriver>();
        services.AddNavigationProvider<RegistrationAdminMenu>();
        services.AddSignalOptionsChangeTokenSource<RegistrationOptions>();

        services.AddDisplayDriver<LoginForm, RegisterUserLoginFormDisplayDriver>();
        services.AddDisplayDriver<RegisterUserForm, RegisterUserFormDisplayDriver>();
        services.AddTransient<IConfigureOptions<RegistrationOptions>, RegistrationOptionsConfigurations>();
        services.AddScoped<ILoginFormEvent, UserModerationLoginFormEvent>();
        services.AddScoped<IRegistrationFormEvents, UserModerationRegistrationFormEvents>();
    }

    public override void Configure(IApplicationBuilder app, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        routes.MapAreaControllerRoute(
            name: RegisterPath,
            areaName: UserConstants.Features.Users,
            pattern: RegisterPath,
            defaults: new
            {
                controller = RegistrationControllerName,
                action = RegisterPath,
            }
        );

        routes.MapAreaControllerRoute(
            name: ConfirmEmailSent,
            areaName: UserConstants.Features.Users,
            pattern: ConfirmEmailSent,
            defaults: new
            {
                controller = RegistrationControllerName,
                action = ConfirmEmailSent,
            }
        );

        routes.MapAreaControllerRoute(
            name: RegistrationPending,
            areaName: UserConstants.Features.Users,
            pattern: RegistrationPending,
            defaults: new
            {
                controller = RegistrationControllerName,
                action = RegistrationPending,
            }
        );
    }
}

[Feature(UserConstants.Features.UserRegistration)]
[RequireFeatures("OrchardCore.RateLimits")]
public sealed class RegistrationRateLimitsStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.Configure<RateLimitsOptions>(options =>
            options.AddRouteRateLimit(RateLimitRouteNames.Register, HttpMethods.Post, RateLimitPartitionHelpers.CreateSlidingWindowPerIpPolicy(UserRateLimiterPolicyNames.UserRegistration, 20)));
    }
}

[Feature(UserConstants.Features.UserRegistration)]
[RequireFeatures("OrchardCore.Deployment")]
public sealed class RegistrationDeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddSiteSettingsPropertyDeploymentStep<RegistrationSettings, RegistrationDeploymentStartup>(S => S["Registration settings"], S => S["Exports the Registration settings."]);
    }
}

[Feature(UserConstants.Features.ResetPassword)]
public sealed class ResetPasswordStartup : StartupBase
{
    private const string ForgotPasswordPath = "ForgotPassword";
    private const string ForgotPasswordConfirmationPath = "ForgotPasswordConfirmation";
    private const string ResetPasswordPath = "ResetPassword";
    private const string ResetPasswordConfirmationPath = "ResetPasswordConfirmation";
    private const string ResetPasswordControllerName = "ResetPassword";

    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IConfigureOptions<IdentityOptions>, PasswordResetIdentityOptionsConfigurations>()
            .AddTransient<PasswordResetTokenProvider>()
            .AddOptions<PasswordResetTokenProviderOptions>();

        services.AddSiteDisplayDriver<ResetPasswordSettingsDisplayDriver>();
        services.AddNavigationProvider<ResetPasswordAdminMenu>();

        services.AddDisplayDriver<ResetPasswordForm, ResetPasswordFormDisplayDriver>();
        services.AddDisplayDriver<LoginForm, ForgotPasswordLoginFormDisplayDriver>();
        services.AddDisplayDriver<ForgotPasswordForm, ForgotPasswordFormDisplayDriver>();
    }

    public override void Configure(IApplicationBuilder app, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        routes.MapAreaControllerRoute(
            name: "ForgotPassword",
            areaName: UserConstants.Features.Users,
            pattern: ForgotPasswordPath,
            defaults: new
            {
                controller = ResetPasswordControllerName,
                action = nameof(ResetPasswordController.ForgotPassword),
            }
        );
        routes.MapAreaControllerRoute(
            name: "ForgotPasswordConfirmation",
            areaName: UserConstants.Features.Users,
            pattern: ForgotPasswordConfirmationPath,
            defaults: new
            {
                controller = ResetPasswordControllerName,
                action = nameof(ResetPasswordController.ForgotPasswordConfirmation),
            }
        );
        routes.MapAreaControllerRoute(
            name: "ResetPassword",
            areaName: UserConstants.Features.Users,
            pattern: ResetPasswordPath,
            defaults: new
            {
                controller = ResetPasswordControllerName,
                action = nameof(ResetPasswordController.ResetPassword),
            }
        );
        routes.MapAreaControllerRoute(
            name: "ResetPasswordConfirmation",
            areaName: UserConstants.Features.Users,
            pattern: ResetPasswordConfirmationPath,
            defaults: new
            {
                controller = ResetPasswordControllerName,
                action = nameof(ResetPasswordController.ResetPasswordConfirmation),
            }
        );
    }
}

[Feature(UserConstants.Features.ResetPassword)]
[RequireFeatures("OrchardCore.RateLimits")]
public sealed class ResetPasswordRateLimitsStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.Configure<RateLimitsOptions>(options =>
        {
            options.AddRouteRateLimit(RateLimitRouteNames.ForgotPassword, HttpMethods.Post, RateLimitPartitionHelpers.CreateSlidingWindowPerIpPolicy(UserRateLimiterPolicyNames.PasswordRecovery, 20));
            options.AddRouteRateLimit(RateLimitRouteNames.ResetPassword, HttpMethods.Post, RateLimitPartitionHelpers.CreateSlidingWindowPerIpPolicy(UserRateLimiterPolicyNames.PasswordRecovery, 20));
        });
    }
}

[Feature(UserConstants.Features.ResetPassword)]
[RequireFeatures("OrchardCore.Deployment")]
public sealed class ResetPasswordDeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddSiteSettingsPropertyDeploymentStep<ResetPasswordSettings, ResetPasswordDeploymentStartup>(S => S["Reset password settings"], S => S["Exports the Reset Password settings."]);
    }
}

[Feature("OrchardCore.Users.CustomUserSettings")]
public sealed class CustomUserSettingsStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<CustomUserSettingsManagementService>();
        services.AddDisplayDriver<User, CustomUserSettingsDisplayDriver>();
        services.AddPermissionProvider<CustomUserSettingsPermissions>();
        services.AddDeployment<CustomUserSettingsDeploymentSource, CustomUserSettingsDeploymentStep, CustomUserSettingsDeploymentStepDriver>();
        services.AddScoped<IDeploymentStepDefinition>(provider => new NamedSelectionDeploymentStepDefinition<CustomUserSettingsDeploymentStep>(
            nameof(CustomUserSettingsDeploymentStep), "settingsTypeNames",
            () => provider.GetRequiredService<CustomUserSettingsService>().GetAllSettingsTypeNamesAsync(),
            step => (step.IncludeAll, step.SettingsTypeNames),
            (step, includeAll, names) => { step.IncludeAll = includeAll; step.SettingsTypeNames = names; }));
        services.AddScoped<IStereotypesProvider, CustomUserSettingsStereotypesProvider>();

        services.Configure<ContentTypeDefinitionOptions>(options =>
        {
            options.Stereotypes.TryAdd("CustomUserSettings", new ContentTypeDefinitionDriverOptions
            {
                ShowCreatable = false,
                ShowListable = false,
                ShowDraftable = false,
                ShowVersionable = false,
            });
        });
    }
    /// <summary>
    /// Maps feature-owned custom user settings management endpoints.
    /// </summary>
    public override void Configure(IApplicationBuilder app, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
        => routes.AddCustomUserSettingsManagementEndpoints();
}

[Feature("OrchardCore.Users.CustomUserSettings")]
[RequireFeatures("OrchardCore.DataLocalization")]
public sealed class CustomUserSettingsDataLocalizationStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<ILocalizationDataProvider, CustomUserSettingsTabLocalizationDataProvider>();
    }
}

[RequireFeatures("OrchardCore.Deployment")]
public sealed class UserDeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDeployment<AllUsersDeploymentSource, AllUsersDeploymentStep, AllUsersDeploymentStepDriver>();
        services.AddSingleton<IDeploymentStepDefinition>(new EmptyDeploymentStepDefinition<AllUsersDeploymentStep>(nameof(AllUsersDeploymentStep),
            "Exports user records including password hashes and security tokens. Requires ManageUsers; keep artifacts private."));
    }
}
