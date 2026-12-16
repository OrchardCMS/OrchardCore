using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.Notifications;
using OrchardCore.Data.Migration;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Models;
using OrchardCore.Sms.Handlers;
using OrchardCore.Sms.Migrations;
using OrchardCore.Sms.Models;
using OrchardCore.Security.Permissions;
using OrchardCore.Sms.Activities;
using OrchardCore.Sms.Drivers;
using OrchardCore.Sms.Services;
using OrchardCore.Sms.ViewModels;
using OrchardCore.Workflows.Activities;
using OrchardCore.Workflows.Helpers;
using OrchardCore.Workflows.Options;

namespace OrchardCore.Sms;

public sealed class Startup : StartupBase
{
    private readonly IHostEnvironment _hostEnvironment;

    public Startup(IHostEnvironment hostEnvironment)
    {
        _hostEnvironment = hostEnvironment;
    }

    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddSmsServices();

        if (_hostEnvironment.IsDevelopment())
        {
            services.AddLogSmsProvider();
        }

        // The SMS providers are offered as integrations of the 'Sms' type.
        services
            .AddIntegrationType<SmsIntegrationHandler>(SmsConstants.IntegrationType, (type, S) =>
            {
                type.DisplayName = S["SMS"];
                type.Description = S["Services that send the SMS messages of the site, such as notifications and two-factor authentication codes."];
                type.Icon = "fa-solid fa-comment-sms";
                type.Position = 20;
            })
            .AddIntegrationHandler<SmsIntegrationHandler>()
            .AddScoped<IDefaultIntegrationStore, SmsDefaultIntegrationStore>()
            .AddDataMigration<SmsMigrations>();

        services.AddPermissionProvider<SmsPermissionProvider>();
        services.AddNavigationProvider<AdminMenu>();

        // Builds the editor of the test SMS page.
        services.AddDisplayDriver<SmsTestViewModel, SmsTestDisplayDriver>();
    }
}

/// <summary>
/// The services of the Twilio provider, enabled once a Twilio integration is saved.
/// </summary>
[Feature(TwilioConstants.ProviderName)]
public sealed class TwilioStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddTwilioSmsProvider()
            .AddDataMigration<TwilioIntegrationMigrations>();
    }
}

/// <summary>
/// The editor of the Twilio integration, available as soon as SMS integrations can be configured.
/// </summary>
[Feature(TwilioConstants.UIFeatureId)]
[RequireFeatures(IntegrationConstants.FeatureId, SmsConstants.FeatureId)]
public sealed class TwilioUIStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDisplayDriver<Integration, TwilioIntegrationDisplayDriver>();

        services.AddIntegrationCredential<TwilioIntegrationDisplayDriver>((credential, S) =>
        {
            credential.ProviderName = TwilioConstants.ProviderName;
            credential.SettingsName = nameof(TwilioSettings);
            credential.ValueProperty = nameof(TwilioSettings.AuthToken);
            credential.SecretNameProperty = nameof(TwilioSettings.AuthTokenSecretName);
            credential.ProtectorName = TwilioSmsProvider.ProtectorName;
            credential.SecretNamePrefix = TwilioConstants.SecretNamePrefix;
            credential.DisplayName = S["Auth token"];
        });
    }
}

[Feature("OrchardCore.Notifications.Sms")]
public sealed class NotificationsStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<INotificationMethodProvider, SmsNotificationProvider>();
    }
}

[RequireFeatures("OrchardCore.Workflows")]
public sealed class WorkflowsStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.Configure<WorkflowOptions>(options => options.CategoryIcons[ActivityCategoryLocalizationSources.Messaging.Value] = "fa-solid fa-envelope");

        services.AddActivity<SmsTask, SmsTaskDisplayDriver>();
    }
}
