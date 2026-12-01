using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrchardCore.Data.Migration;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Email.Azure.Drivers;
using OrchardCore.Email.Azure.Migrations;
using OrchardCore.Email.Azure.Models;
using OrchardCore.Email.Azure.Services;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Configuration;
using OrchardCore.Integrations.Models;
using OrchardCore.Secrets;

namespace OrchardCore.Email.Azure;

public sealed class Startup
{
    private readonly IShellConfiguration _shellConfiguration;

    public Startup(IShellConfiguration shellConfiguration)
    {
        _shellConfiguration = shellConfiguration;
    }

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddEmailProviderOptionsConfiguration<AzureEmailProviderOptionsConfigurations>()
            .AddDisplayDriver<Integration, AzureEmailIntegrationDisplayDriver>()
            .AddDataMigration<AzureEmailIntegrationMigrations>();

        services.AddIntegrationCredential<AzureEmailIntegrationDisplayDriver>((credential, S) =>
        {
            credential.ProviderName = AzureEmailConstants.ProviderName;
            credential.SettingsName = nameof(AzureEmailSettings);
            credential.ValueProperty = nameof(AzureEmailSettings.ConnectionString);
            credential.SecretNameProperty = nameof(AzureEmailSettings.ConnectionStringSecretName);
            credential.ProtectorName = AzureEmailConstants.ProtectorName;
            credential.SecretNamePrefix = AzureEmailConstants.SecretNamePrefix;
            credential.DisplayName = S["Connection string"];
        });

        services.AddOptions<DefaultAzureEmailOptions>().Configure<ShellSettings, ILoggerFactory>((options, shellSettings, loggerFactory) =>
        {
            // The 'OrchardCore_Email_Azure' and 'OrchardCore_Email_AzureCommunicationServices' sections are deprecated and will be removed
            // in a future major version, use 'Email:Azure' instead.
            var section = _shellConfiguration
                .GetSectionCompat("Email:Azure", "OrchardCore_Email_Azure", "OrchardCore_Email_AzureCommunicationServices");
            section.Bind(options);
            section.WarnIfLegacySecretConfigured(
                loggerFactory.CreateLogger(SecretConfigurationExtensions.LoggerCategory),
                shellSettings.Name, "Azure Email", "ConnectionString");

            options.IsEnabled = options.ConfigurationExists();
        });
    }
}
