using Fluid;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Configuration;
using OrchardCore.Secrets;

namespace OrchardCore.Email.Smtp.Services;

/// <summary>
/// Creates the <see cref="SmtpOptions"/> an SMTP integration sends email with, from its <see cref="SmtpSettings"/>.
/// </summary>
public sealed class SmtpIntegrationOptionsFactory
{
    private const string PickupDirectoryLocationBaseKey = nameof(SmtpOptions.PickupDirectoryLocationBase);

    private readonly FluidParser _fluidParser;
    private readonly IShellConfiguration _shellConfiguration;
    private readonly ShellOptions _shellOptions;
    private readonly ShellSettings _shellSettings;
    private readonly IDataProtectionProvider _dataProtectionProvider;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger _logger;

    public SmtpIntegrationOptionsFactory(
        FluidParser fluidParser,
        IShellConfiguration shellConfiguration,
        IOptions<ShellOptions> shellOptions,
        ShellSettings shellSettings,
        IDataProtectionProvider dataProtectionProvider,
        IServiceProvider serviceProvider,
        ILogger<SmtpIntegrationOptionsFactory> logger)
    {
        _fluidParser = fluidParser;
        _shellConfiguration = shellConfiguration;
        _shellOptions = shellOptions.Value;
        _shellSettings = shellSettings;
        _dataProtectionProvider = dataProtectionProvider;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    /// <summary>
    /// Creates the options of an SMTP integration.
    /// </summary>
    /// <param name="settings">The settings of the integration.</param>
    /// <param name="isEnabled">Whether the integration is enabled.</param>
    /// <returns>
    /// The options, with the password read from its secret or unprotected, and the pickup directory resolved. The
    /// options are disabled when the integration is, or when its settings are incomplete or invalid.
    /// </returns>
    public async Task<SmtpOptions> CreateAsync(SmtpSettings settings, bool isEnabled)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var options = new SmtpOptions
        {
            DefaultSender = settings.DefaultSender,
            DeliveryMethod = settings.DeliveryMethod,
            PickupDirectoryLocation = settings.PickupDirectoryLocation,
            Host = settings.Host,
            Port = settings.Port,
            ProxyHost = settings.ProxyHost,
            ProxyPort = settings.ProxyPort,
            EncryptionMethod = settings.EncryptionMethod,
            AutoSelectEncryption = settings.AutoSelectEncryption,
            RequireCredentials = settings.RequireCredentials,
            UseDefaultCredentials = settings.UseDefaultCredentials,
            UserName = settings.UserName,
            IgnoreInvalidSslCertificate = settings.IgnoreInvalidSslCertificate,
        };

        options.Password = await _serviceProvider.GetSecretValueAsync(
            settings.PasswordSecretName,
            settings.Password,
            _dataProtectionProvider.CreateProtector(SmtpIntegrationConstants.ProtectorName),
            _logger);

        if (settings.DeliveryMethod == SmtpDeliveryMethod.SpecifiedPickupDirectory)
        {
            ConfigurePickupDirectory(options, settings.PickupDirectoryLocation);
        }

        options.IsEnabled = isEnabled
            && options.ConfigurationExists()
            && (options.DeliveryMethod != SmtpDeliveryMethod.SpecifiedPickupDirectory || options.PickupDirectoryLocation is not null);

        return options;
    }

    private void ConfigurePickupDirectory(SmtpOptions options, string pickupDirectoryLocation)
    {
        try
        {
            options.PickupDirectoryLocation = pickupDirectoryLocation;

            SmtpPickupDirectoryResolver.ConfigurePickupDirectory(
                options,
                GetConfiguredPickupDirectoryLocationBase(),
                _fluidParser,
                _shellOptions,
                _shellSettings);
        }
        catch (Exception e)
        {
            options.PickupDirectoryLocationBase = null;
            options.PickupDirectoryLocation = null;
            _logger.LogCritical(e, "Unable to resolve SMTP pickup directory location.");
        }
    }

    // The 'OrchardCore_Email_Smtp' and 'OrchardCore_Email' sections are deprecated and will be removed in a future major version, use 'Email:Smtp' instead.
    private string GetConfiguredPickupDirectoryLocationBase()
        => _shellConfiguration.GetSectionCompat("Email:Smtp", "OrchardCore_Email_Smtp", "OrchardCore_Email")[PickupDirectoryLocationBaseKey];
}
