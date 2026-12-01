using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrchardCore.Data.Migration;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Configuration;
using OrchardCore.Integrations.Models;
using OrchardCore.Modules;
using OrchardCore.Secrets;
using OrchardCore.Sms.Azure.Drivers;
using OrchardCore.Sms.Azure.Migrations;
using OrchardCore.Sms.Azure.Models;

namespace OrchardCore.Sms.Azure;

public sealed class Startup : StartupBase
{
    private readonly IShellConfiguration _shellConfiguration;

    public Startup(IShellConfiguration shellConfiguration)
    {
        _shellConfiguration = shellConfiguration;
    }

    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddAzureSmsProvider()
            .AddDisplayDriver<Integration, AzureSmsIntegrationDisplayDriver>()
            .AddDataMigration<AzureSmsIntegrationMigrations>();

        services.AddIntegrationCredential<AzureSmsIntegrationDisplayDriver>((credential, S) =>
        {
            credential.ProviderName = AzureSmsConstants.ProviderName;
            credential.SettingsName = nameof(AzureSmsSettings);
            credential.ValueProperty = nameof(AzureSmsSettings.ConnectionString);
            credential.SecretNameProperty = nameof(AzureSmsSettings.ConnectionStringSecretName);
            credential.ProtectorName = AzureSmsConstants.ProtectorName;
            credential.SecretNamePrefix = AzureSmsConstants.SecretNamePrefix;
            credential.DisplayName = S["Connection string"];
        });

        services.AddOptions<DefaultAzureSmsOptions>().Configure<ShellSettings, ILoggerFactory>((options, shellSettings, loggerFactory) =>
        {
            // The 'OrchardCore_Sms_AzureCommunicationServices' section is deprecated and will be removed in a future major version, use 'Sms:Azure' instead.
            var section = _shellConfiguration.GetSectionCompat("Sms:Azure", "OrchardCore_Sms_AzureCommunicationServices");
            section.Bind(options);
            section.WarnIfLegacySecretConfigured(
                loggerFactory.CreateLogger(SecretConfigurationExtensions.LoggerCategory),
                shellSettings.Name, "Azure SMS", "ConnectionString");

            options.IsEnabled = options.ConfigurationExists();
        });
    }
}
