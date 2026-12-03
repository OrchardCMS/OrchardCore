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
using OrchardCore.Integrations;
using OrchardCore.Integrations.Models;
using OrchardCore.Modules;
using OrchardCore.Secrets;

namespace OrchardCore.Email.Azure;

/// <summary>
/// The services of the provider, enabled once an integration is saved.
/// </summary>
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
            .AddDataMigration<AzureEmailIntegrationMigrations>();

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

/// <summary>
/// The editor of the integrations, available as soon as email integrations can be configured.
/// </summary>
[Feature(AzureEmailConstants.UIFeatureId)]
[RequireFeatures(IntegrationConstants.FeatureId, EmailConstants.FeatureId)]
public sealed class UIStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDisplayDriver<Integration, AzureEmailIntegrationDisplayDriver>();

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
    }
}
