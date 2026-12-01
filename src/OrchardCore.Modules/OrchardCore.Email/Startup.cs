using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Data.Migration;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Email.Drivers;
using OrchardCore.Email.Handlers;
using OrchardCore.Email.Migrations;
using OrchardCore.Email.Services;
using OrchardCore.Email.ViewModels;
using OrchardCore.Integrations;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.Security.Permissions;

namespace OrchardCore.Email;

public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddEmailServices()
            .AddSignalOptionsChangeTokenSource<EmailOptions>()
            .AddSignalOptionsChangeTokenSource<EmailProviderOptions>()
            .AddSiteDisplayDriver<EmailSettingsDisplayDriver>()
            .AddSiteSettingsPermission(EmailSettings.GroupId, EmailPermissions.ManageEmailSettings)
            .AddPermissionProvider<Permissions>()
            .AddNavigationProvider<AdminMenu>();

        services.AddDataMigration<EmailMigrations>();

        // The email providers are offered as integrations of the 'Email' type.
        services
            .AddIntegrationType<EmailIntegrationHandler>(EmailConstants.IntegrationType, (type, S) =>
            {
                type.DisplayName = S["Email"];
                type.Description = S["Services that send the email of the site, such as notifications and password resets."];
                type.Icon = "fa-solid fa-envelope";
                type.Position = 10;
            })
            .AddIntegrationHandler<EmailIntegrationHandler>()
            .AddScoped<IDefaultIntegrationStore, EmailDefaultIntegrationStore>();

        // Builds the editor of the test email page.
        services.AddDisplayDriver<EmailTestViewModel, EmailTestDisplayDriver>();
    }
}
