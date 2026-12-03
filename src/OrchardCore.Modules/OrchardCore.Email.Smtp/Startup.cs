using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Data.Migration;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Email.Smtp.Drivers;
using OrchardCore.Email.Smtp.Extensions;
using OrchardCore.Email.Smtp.Migrations;
using OrchardCore.Email.Smtp.Services;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Configuration;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Models;
using OrchardCore.Modules;
using OrchardCore.Secrets;

namespace OrchardCore.Email.Smtp;

/// <summary>
/// The services of the SMTP provider, enabled once an SMTP integration is saved.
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
        services.AddSmtpEmailProvider()
            .AddScoped<SmtpIntegrationOptionsFactory>()
            .AddDataMigration<SmtpIntegrationMigrations>()
            .AddTransient<IPostConfigureOptions<DefaultSmtpOptions>, DefaultSmtpOptionsConfiguration>();

        services.AddOptions<DefaultSmtpOptions>().Configure<ShellSettings, ILoggerFactory>((options, shellSettings, loggerFactory) =>
        {
            // The 'OrchardCore_Email_Smtp' and 'OrchardCore_Email' sections are deprecated and will be removed in a future major version,
            // use 'Email:Smtp' instead.
            var section = _shellConfiguration.GetSectionCompat("Email:Smtp", "OrchardCore_Email_Smtp", "OrchardCore_Email");
            section.Bind(options);
            section.WarnIfLegacySecretConfigured(
                loggerFactory.CreateLogger(SecretConfigurationExtensions.LoggerCategory),
                shellSettings.Name, "SMTP", "Password");

            options.IsEnabled = options.ConfigurationExists();
        });
    }
}

/// <summary>
/// The editor of the SMTP integrations, available as soon as email integrations can be configured.
/// </summary>
[Feature(SmtpIntegrationConstants.UIFeatureId)]
[RequireFeatures(IntegrationConstants.FeatureId, EmailConstants.FeatureId)]
public sealed class UIStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDisplayDriver<Integration, SmtpIntegrationDisplayDriver>();

        services.AddIntegrationCredential<SmtpIntegrationDisplayDriver>((credential, S) =>
        {
            credential.ProviderName = SmtpIntegrationConstants.ProviderName;
            credential.SettingsName = nameof(SmtpSettings);
            credential.ValueProperty = nameof(SmtpSettings.Password);
            credential.SecretNameProperty = nameof(SmtpSettings.PasswordSecretName);
            credential.ProtectorName = SmtpIntegrationConstants.ProtectorName;
            credential.SecretNamePrefix = SmtpIntegrationConstants.SecretNamePrefix;
            credential.DisplayName = S["Password"];
        });
    }
}
