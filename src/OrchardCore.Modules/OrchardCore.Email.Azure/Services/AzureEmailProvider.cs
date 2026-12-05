using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OrchardCore.Email.Azure.Models;
using OrchardCore.Entities;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Models;
using OrchardCore.Secrets;

namespace OrchardCore.Email.Azure.Services;

/// <summary>
/// Sends email with the settings of an Azure Communication Services email integration.
/// </summary>
public class AzureEmailProvider : AzureEmailProviderBase<AzureEmailOptions>
{
    /// <summary>
    /// The technical name of the Azure provider configured in the site settings, before Azure Communication Services
    /// were configured as integrations. The integration migrated from these settings replaces it as the default
    /// email provider.
    /// </summary>
    public const string TechnicalName = "Azure";

    private readonly string _integrationId;
    private readonly string _integrationName;
    private readonly IIntegrationStore _integrationStore;
    private readonly IDataProtectionProvider _dataProtectionProvider;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger _logger;

    public AzureEmailProvider(
        Integration integration,
        IIntegrationStore integrationStore,
        IDataProtectionProvider dataProtectionProvider,
        IServiceProvider serviceProvider,
        ILogger<AzureEmailProvider> logger,
        IStringLocalizer<AzureEmailProvider> stringLocalizer)
        : base(logger, stringLocalizer)
    {
        ArgumentNullException.ThrowIfNull(integration);

        _integrationId = integration.Id;
        _integrationName = integration.Name;
        _integrationStore = integrationStore;
        _dataProtectionProvider = dataProtectionProvider;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public override LocalizedString DisplayName
        => new(_integrationName, _integrationName);

    protected override async ValueTask<AzureEmailOptions> GetOptionsAsync()
    {
        // The integration is read again, so that the latest settings are used.
        var integration = await _integrationStore.FindByIdAsync(_integrationId);

        if (integration is null)
        {
            return null;
        }

        var settings = integration.GetOrCreate<AzureEmailSettings>();

        var options = new AzureEmailOptions
        {
            DefaultSender = settings.DefaultSender,
            ConnectionString = await _serviceProvider.GetSecretValueAsync(
                settings.ConnectionStringSecretName,
                settings.ConnectionString,
                _dataProtectionProvider.CreateProtector(AzureEmailConstants.ProtectorName),
                _logger),
        };

        options.IsEnabled = integration.IsEnabled && options.ConfigurationExists();

        return options;
    }
}
