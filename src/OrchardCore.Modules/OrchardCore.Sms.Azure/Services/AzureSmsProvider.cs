using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OrchardCore.Entities;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Models;
using OrchardCore.Secrets;
using OrchardCore.Sms.Azure.Models;

namespace OrchardCore.Sms.Azure.Services;

/// <summary>
/// Sends SMS messages with the settings of an Azure Communication Services SMS integration.
/// </summary>
public sealed class AzureSmsProvider : AzureSmsProviderBase<AzureSmsOptions>
{
    /// <summary>
    /// The technical name of the Azure provider configured in the site settings, before Azure Communication Services
    /// were configured as integrations. The integration migrated from these settings replaces it as the default
    /// SMS provider.
    /// </summary>
    public const string TechnicalName = "Azure";

    private readonly string _integrationId;
    private readonly string _integrationName;
    private readonly IIntegrationStore _integrationStore;
    private readonly IDataProtectionProvider _dataProtectionProvider;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger _logger;

    public AzureSmsProvider(
        Integration integration,
        IIntegrationStore integrationStore,
        IDataProtectionProvider dataProtectionProvider,
        IServiceProvider serviceProvider,
        IPhoneFormatValidator phoneFormatValidator,
        ILogger<AzureSmsProvider> logger,
        IStringLocalizer<AzureSmsProvider> stringLocalizer)
        : base(phoneFormatValidator, logger, stringLocalizer)
    {
        ArgumentNullException.ThrowIfNull(integration);

        _integrationId = integration.Id;
        _integrationName = integration.Name;
        _integrationStore = integrationStore;
        _dataProtectionProvider = dataProtectionProvider;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public override LocalizedString Name
        => new(_integrationName, _integrationName);

    protected override async ValueTask<AzureSmsOptions> GetOptionsAsync()
    {
        // The integration is read again, so that the latest settings are used.
        var integration = await _integrationStore.FindByIdAsync(_integrationId);

        if (integration is null)
        {
            return null;
        }

        var settings = integration.GetOrCreate<AzureSmsSettings>();

        var options = new AzureSmsOptions
        {
            PhoneNumber = settings.PhoneNumber,
            ConnectionString = await _serviceProvider.GetSecretValueAsync(
                settings.ConnectionStringSecretName,
                settings.ConnectionString,
                _dataProtectionProvider.CreateProtector(AzureSmsConstants.ProtectorName),
                _logger),
        };

        options.IsEnabled = integration.IsEnabled && options.ConfigurationExists();

        return options;
    }
}
