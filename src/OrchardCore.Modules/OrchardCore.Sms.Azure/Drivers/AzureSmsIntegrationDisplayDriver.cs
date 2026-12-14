using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Drivers;
using OrchardCore.Integrations.Models;
using OrchardCore.Modules;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.Secrets;
using OrchardCore.Sms.Azure.Models;
using OrchardCore.Sms.Azure.ViewModels;

namespace OrchardCore.Sms.Azure.Drivers;

/// <summary>
/// Edits the <see cref="AzureSmsSettings"/> of Azure Communication Services SMS integrations.
/// </summary>
[Feature(AzureSmsConstants.UIFeatureId)]
internal sealed class AzureSmsIntegrationDisplayDriver : IntegrationProviderDisplayDriver<AzureSmsSettings>
{
    private readonly IPhoneFormatValidator _phoneFormatValidator;

    internal readonly IStringLocalizer S;

    public AzureSmsIntegrationDisplayDriver(
        IPhoneFormatValidator phoneFormatValidator,
        IServiceProvider serviceProvider,
        IStringLocalizer<AzureSmsIntegrationDisplayDriver> stringLocalizer)
        : base(AzureSmsConstants.ProviderName, serviceProvider)
    {
        _phoneFormatValidator = phoneFormatValidator;
        S = stringLocalizer;
    }

    protected override IDisplayResult EditSettings(Integration integration, AzureSmsSettings settings, BuildEditorContext context)
        => Initialize<AzureSettingsViewModel>("AzureSmsSettings_Edit", model =>
        {
            model.PhoneNumber = settings.PhoneNumber;
            model.ConnectionString = SecretInputViewModel.Create(settings.ConnectionString, settings.ConnectionStringSecretName);
            model.ConnectionStringSecretName = IntegrationSecretNames.Suggest(AzureSmsConstants.SecretNamePrefix, integration.Name, nameof(AzureSmsSettings.ConnectionString));
        }).Location(l => l.Zone("Content", "5").Card(SmsAzureLocalizationSources.AzureCommunicationServices, "10"));

    protected override async Task UpdateSettingsAsync(Integration integration, AzureSmsSettings settings, UpdateEditorContext context)
    {
        var model = new AzureSettingsViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        if (string.IsNullOrEmpty(model.PhoneNumber))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.PhoneNumber), S["The phone number is a required."]);
        }
        else if (!_phoneFormatValidator.IsValid(model.PhoneNumber))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.PhoneNumber), S["Invalid phone number."]);
        }

        var connectionString = await UpdateCredentialAsync(model.ConnectionString, context, nameof(model.ConnectionString), AzureSmsConstants.ProtectorName, settings.ConnectionString, settings.ConnectionStringSecretName);

        if (connectionString.Succeeded)
        {
            if (string.IsNullOrEmpty(connectionString.ProtectedValue) && string.IsNullOrEmpty(connectionString.SecretName))
            {
                context.Updater.ModelState.AddModelError(Prefix, nameof(model.ConnectionString), S["Connection string is required."]);
            }
            else
            {
                settings.ConnectionString = connectionString.ProtectedValue;
                settings.ConnectionStringSecretName = connectionString.SecretName;
            }
        }

        // The integration is enabled or disabled as a whole, so the settings don't keep a state of their own.
        settings.IsEnabled = false;
        settings.PhoneNumber = model.PhoneNumber;
    }
}
