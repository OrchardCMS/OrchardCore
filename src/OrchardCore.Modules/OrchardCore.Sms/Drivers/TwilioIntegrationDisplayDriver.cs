using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Entities;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Models;
using OrchardCore.Modules;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.Secrets;
using OrchardCore.Sms.Models;
using OrchardCore.Sms.Services;
using OrchardCore.Sms.ViewModels;

namespace OrchardCore.Sms.Drivers;

/// <summary>
/// Edits the <see cref="TwilioSettings"/> of Twilio integrations.
/// </summary>
[Feature(TwilioConstants.ProviderName)]
internal sealed class TwilioIntegrationDisplayDriver : DisplayDriver<Integration>
{
    private readonly IPhoneFormatValidator _phoneFormatValidator;
    private readonly IDataProtectionProvider _dataProtectionProvider;
    private readonly IServiceProvider _serviceProvider;

    internal readonly IStringLocalizer S;

    public TwilioIntegrationDisplayDriver(
        IPhoneFormatValidator phoneFormatValidator,
        IDataProtectionProvider dataProtectionProvider,
        IServiceProvider serviceProvider,
        IStringLocalizer<TwilioIntegrationDisplayDriver> stringLocalizer)
    {
        _phoneFormatValidator = phoneFormatValidator;
        _dataProtectionProvider = dataProtectionProvider;
        _serviceProvider = serviceProvider;
        S = stringLocalizer;
    }

    // Every driver of the integration editor shares its prefix, so the settings are bound under their own name.
    protected override void BuildPrefix(Integration model, string htmlFieldPrefix)
    {
        base.BuildPrefix(model, htmlFieldPrefix);
        Prefix += "." + nameof(TwilioSettings);
    }

    public override IDisplayResult Edit(Integration integration, BuildEditorContext context)
    {
        if (!IsTwilioIntegration(integration))
        {
            return null;
        }

        var settings = integration.GetOrCreate<TwilioSettings>();

        return Initialize<TwilioSettingsViewModel>("TwilioSettings_Edit", model =>
        {
            model.PhoneNumber = settings.PhoneNumber;
            model.AccountSID = settings.AccountSID;
            model.AuthToken = SecretInputViewModel.Create(settings.AuthToken, settings.AuthTokenSecretName);
            model.AuthTokenSecretName = IntegrationSecretNames.Suggest(TwilioConstants.SecretNamePrefix, integration.Name, nameof(TwilioSettings.AuthToken));
        }).Location(l => l.Zone("Content", "5").Card(S["Twilio account"], "10"));
    }

    public override async Task<IDisplayResult> UpdateAsync(Integration integration, UpdateEditorContext context)
    {
        if (!IsTwilioIntegration(integration))
        {
            return null;
        }

        var settings = integration.GetOrCreate<TwilioSettings>();
        var model = new TwilioSettingsViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        if (string.IsNullOrWhiteSpace(model.PhoneNumber))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.PhoneNumber), S["Phone number requires a value."]);
        }
        else if (!_phoneFormatValidator.IsValid(model.PhoneNumber))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.PhoneNumber), S["Please provide a valid phone number."]);
        }

        if (string.IsNullOrWhiteSpace(model.AccountSID))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.AccountSID), S["Account SID requires a value."]);
        }

        var authToken = await model.AuthToken.UpdateAsync(new SecretInputUpdateContext(
            _serviceProvider,
            _dataProtectionProvider.CreateProtector(TwilioSmsProvider.ProtectorName),
            context.Updater.ModelState,
            $"{Prefix}.{nameof(model.AuthToken)}")
        {
            ProtectedValue = settings.AuthToken,
            SecretName = settings.AuthTokenSecretName,
        });

        if (authToken.Succeeded)
        {
            if (string.IsNullOrEmpty(authToken.ProtectedValue) && string.IsNullOrEmpty(authToken.SecretName))
            {
                context.Updater.ModelState.AddModelError(Prefix, nameof(model.AuthToken), S["Auth Token required a value."]);
            }
            else
            {
                settings.AuthToken = authToken.ProtectedValue;
                settings.AuthTokenSecretName = authToken.SecretName;
            }
        }

        // The integration is enabled or disabled as a whole, so the settings don't keep a state of their own.
        settings.IsEnabled = false;
        settings.PhoneNumber = model.PhoneNumber;
        settings.AccountSID = model.AccountSID;

        integration.Put(settings);

        return Edit(integration, context);
    }

    private static bool IsTwilioIntegration(Integration integration)
        => string.Equals(integration.ProviderName, TwilioConstants.ProviderName, StringComparison.Ordinal);
}
