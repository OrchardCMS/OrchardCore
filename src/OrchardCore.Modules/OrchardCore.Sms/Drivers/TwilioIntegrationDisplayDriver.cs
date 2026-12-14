using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Drivers;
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
[Feature(TwilioConstants.UIFeatureId)]
internal sealed class TwilioIntegrationDisplayDriver : IntegrationProviderDisplayDriver<TwilioSettings>
{
    private readonly IPhoneFormatValidator _phoneFormatValidator;

    internal readonly IStringLocalizer S;

    public TwilioIntegrationDisplayDriver(
        IPhoneFormatValidator phoneFormatValidator,
        IServiceProvider serviceProvider,
        IStringLocalizer<TwilioIntegrationDisplayDriver> stringLocalizer)
        : base(TwilioConstants.ProviderName, serviceProvider)
    {
        _phoneFormatValidator = phoneFormatValidator;
        S = stringLocalizer;
    }

    protected override IDisplayResult EditSettings(Integration integration, TwilioSettings settings, BuildEditorContext context)
        => Initialize<TwilioSettingsViewModel>("TwilioSettings_Edit", model =>
        {
            model.PhoneNumber = settings.PhoneNumber;
            model.AccountSID = settings.AccountSID;
            model.AuthToken = SecretInputViewModel.Create(settings.AuthToken, settings.AuthTokenSecretName);
            model.AuthTokenSecretName = IntegrationSecretNames.Suggest(TwilioConstants.SecretNamePrefix, integration.Name, nameof(TwilioSettings.AuthToken));
        }).Location(l => l.Zone("Content", "5").Card(SmsLocalizationSources.TwilioAccount, "10"));

    protected override async Task UpdateSettingsAsync(Integration integration, TwilioSettings settings, UpdateEditorContext context)
    {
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

        var authToken = await UpdateCredentialAsync(model.AuthToken, context, nameof(model.AuthToken), TwilioSmsProvider.ProtectorName, settings.AuthToken, settings.AuthTokenSecretName);

        if (authToken.Succeeded)
        {
            if (string.IsNullOrEmpty(authToken.ProtectedValue) && string.IsNullOrEmpty(authToken.SecretName))
            {
                context.Updater.ModelState.AddModelError(Prefix, nameof(model.AuthToken), S["Auth token requires a value."]);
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
    }
}
