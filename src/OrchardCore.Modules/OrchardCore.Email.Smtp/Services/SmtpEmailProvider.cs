using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OrchardCore.Entities;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Models;

namespace OrchardCore.Email.Smtp.Services;

/// <summary>
/// Sends email with the settings of an SMTP integration.
/// </summary>
public class SmtpEmailProvider : SmtpEmailProviderBase<SmtpOptions>
{
    /// <summary>
    /// The technical name of the SMTP provider configured in the site settings, before SMTP servers were configured
    /// as integrations. The SMTP integration migrated from these settings replaces it as the default email provider.
    /// </summary>
    public const string TechnicalName = "SMTP";

    private readonly string _integrationId;
    private readonly string _integrationName;
    private readonly IIntegrationStore _integrationStore;
    private readonly SmtpIntegrationOptionsFactory _optionsFactory;

    public SmtpEmailProvider(
        Integration integration,
        IIntegrationStore integrationStore,
        SmtpIntegrationOptionsFactory optionsFactory,
        IEmailAddressValidator emailAddressValidator,
        ILogger<SmtpEmailProvider> logger,
        IStringLocalizer<SmtpEmailProvider> stringLocalizer)
        : base(emailAddressValidator, logger, stringLocalizer)
    {
        ArgumentNullException.ThrowIfNull(integration);

        _integrationId = integration.Id;
        _integrationName = integration.Name;
        _integrationStore = integrationStore;
        _optionsFactory = optionsFactory;
    }

    public override LocalizedString DisplayName
        => new(_integrationName, _integrationName);

    protected override async ValueTask<SmtpOptions> GetOptionsAsync()
    {
        // The integration is read again, so that the latest settings are used.
        var integration = await _integrationStore.FindByIdAsync(_integrationId);

        if (integration is null)
        {
            return null;
        }

        return await _optionsFactory.CreateAsync(integration.GetOrCreate<SmtpSettings>(), integration.IsEnabled);
    }
}
