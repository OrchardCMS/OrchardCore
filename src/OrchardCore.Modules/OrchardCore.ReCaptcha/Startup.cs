using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.Data.Migration;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Models;
using OrchardCore.Modules;
using OrchardCore.ReCaptcha.Configuration;
using OrchardCore.ReCaptcha.Core;
using OrchardCore.ReCaptcha.Drivers;
using OrchardCore.ReCaptcha.Handlers;
using OrchardCore.ReCaptcha.Migrations;
using OrchardCore.ReCaptcha.Services;
using OrchardCore.ReCaptcha.Users.Handlers;
using OrchardCore.Users;
using OrchardCore.Users.Events;
using OrchardCore.Users.Models;

namespace OrchardCore.ReCaptcha;

/// <summary>
/// The services of the Google reCAPTCHA provider, enabled once its integration is saved.
/// </summary>
[Feature(ReCaptchaIntegrationConstants.ProviderName)]
public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddReCaptcha();

        // The settings are read from the enabled reCAPTCHA integration, created from the admin, a recipe or the
        // configuration of the tenant.
        services.AddTransient<IConfigureOptions<ReCaptchaSettings>, ReCaptchaIntegrationOptionsConfiguration>();
        services.AddIntegrationHandler<ReCaptchaIntegrationHandler>();
        services.AddDataMigration<ReCaptchaIntegrationMigrations>();
    }
}

/// <summary>
/// The 'Captcha' integrations and the editor of the reCAPTCHA integration, available as soon as integrations can be
/// configured.
/// </summary>
[Feature(ReCaptchaIntegrationConstants.UIFeatureId)]
[RequireFeatures(IntegrationConstants.FeatureId)]
public sealed class UIStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddIntegrationType<ReCaptchaIntegrationDisplayDriver>(ReCaptchaIntegrationConstants.CaptchaIntegrationType, (type, S) =>
        {
            type.DisplayName = S["Captcha"];
            type.Description = S["Services that protect the forms of the site, such as the login and registration forms, against robots."];
            type.Icon = "fa-solid fa-robot";
            type.Position = 30;
        });

        services.AddDisplayDriver<Integration, ReCaptchaIntegrationDisplayDriver>();

        services.AddIntegrationCredential<ReCaptchaIntegrationDisplayDriver>((credential, S) =>
        {
            credential.ProviderName = ReCaptchaIntegrationConstants.ProviderName;
            credential.SettingsName = nameof(ReCaptchaSettings);
            credential.ValueProperty = nameof(ReCaptchaSettings.SecretKey);
            credential.SecretNameProperty = nameof(ReCaptchaSettings.SecretKeySecretName);
            credential.ProtectorName = ReCaptchaIntegrationConstants.ProtectorName;
            credential.SecretNamePrefix = ReCaptchaIntegrationConstants.SecretNamePrefix;
            credential.DisplayName = S["Secret key"];
        });
    }
}

[Feature("OrchardCore.ReCaptcha.Users")]
public sealed class UsersStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<IRegistrationFormEvents, RegistrationFormEventHandler>();
        services.AddScoped<ILoginFormEvent, LoginFormEventEventHandler>();
        services.AddScoped<IPasswordRecoveryFormEvents, PasswordRecoveryFormEventEventHandler>();
        services.AddDisplayDriver<LoginForm, ReCaptchaLoginFormDisplayDriver>();
    }
}

[Feature("OrchardCore.ReCaptcha.Users")]
[RequireFeatures(UserConstants.Features.ResetPassword)]
public sealed class UsersResetPasswordStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDisplayDriver<ForgotPasswordForm, ReCaptchaForgotPasswordFormDisplayDriver>();
        services.AddDisplayDriver<ResetPasswordForm, ReCaptchaResetPasswordFormDisplayDriver>();
    }
}

[Feature("OrchardCore.ReCaptcha.Users")]
[RequireFeatures(UserConstants.Features.UserRegistration)]
public sealed class UsersRegistrationStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDisplayDriver<RegisterUserForm, RegisterUserFormDisplayDriver>();
    }
}
