using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.Notifications;
using OrchardCore.Secrets;
using OrchardCore.Security.Permissions;
using OrchardCore.Settings;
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

        services.AddTwilioSmsProvider()
            .AddSiteDisplayDriver<TwilioSettingsDisplayDriver>();

        services.AddPermissionProvider<SmsPermissionProvider>();
        services.AddScoped<ISiteSettingsSectionProvider, SmsSettingsSectionProvider>();
        services.AddScoped<ISiteSettingsSectionProvider, TwilioSettingsSectionProvider>();
        services.AddSiteDisplayDriver<SmsSettingsDisplayDriver>();
        services.AddNavigationProvider<AdminMenu>();

        // Builds the editor of the test SMS page.
        services.AddDisplayDriver<SmsTestViewModel, SmsTestDisplayDriver>();
    }
}

[RequireFeatures("OrchardCore.Secrets")]
public sealed class SecretsStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDisplayDriver<SecretMigration, TwilioSecretMigrationDisplayDriver>();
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
