using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Entities;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Models;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.Secrets;
using OrchardCore.Sms.Azure.Models;
using OrchardCore.Sms.Azure.ViewModels;

namespace OrchardCore.Sms.Azure.Drivers;

/// <summary>
/// Edits the <see cref="AzureSmsSettings"/> of Azure Communication Services SMS integrations.
/// </summary>
internal sealed class AzureSmsIntegrationDisplayDriver : DisplayDriver<Integration>
{
    private readonly IPhoneFormatValidator _phoneFormatValidator;
    private readonly IDataProtectionProvider _dataProtectionProvider;
    private readonly IServiceProvider _serviceProvider;

    internal readonly IStringLocalizer S;

    public AzureSmsIntegrationDisplayDriver(
        IPhoneFormatValidator phoneFormatValidator,
        IDataProtectionProvider dataProtectionProvider,
        IServiceProvider serviceProvider,
        IStringLocalizer<AzureSmsIntegrationDisplayDriver> stringLocalizer)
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
        Prefix += "." + nameof(AzureSmsSettings);
    }

    public override IDisplayResult Edit(Integration integration, BuildEditorContext context)
    {
        if (!IsAzureSmsIntegration(integration))
        {
            return null;
        }

        var settings = integration.GetOrCreate<AzureSmsSettings>();

        return Initialize<AzureSettingsViewModel>("AzureSmsSettings_Edit", model =>
        {
            model.PhoneNumber = settings.PhoneNumber;
            model.ConnectionString = SecretInputViewModel.Create(settings.ConnectionString, settings.ConnectionStringSecretName);
            model.ConnectionStringSecretName = IntegrationSecretNames.Suggest(AzureSmsConstants.SecretNamePrefix, integration.Name, nameof(AzureSmsSettings.ConnectionString));
        }).Location(l => l.Zone("Content", "5").Card(S["Azure Communication Services"], "10"));
    }

    public override async Task<IDisplayResult> UpdateAsync(Integration integration, UpdateEditorContext context)
    {
        if (!IsAzureSmsIntegration(integration))
        {
            return null;
        }

        var settings = integration.GetOrCreate<AzureSmsSettings>();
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

        var connectionString = await model.ConnectionString.UpdateAsync(new SecretInputUpdateContext(
            _serviceProvider,
            _dataProtectionProvider.CreateProtector(AzureSmsConstants.ProtectorName),
            context.Updater.ModelState,
            $"{Prefix}.{nameof(model.ConnectionString)}")
        {
            ProtectedValue = settings.ConnectionString,
            SecretName = settings.ConnectionStringSecretName,
        });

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

        integration.Put(settings);

        return Edit(integration, context);
    }

    private static bool IsAzureSmsIntegration(Integration integration)
        => string.Equals(integration.ProviderName, AzureSmsConstants.ProviderName, StringComparison.Ordinal);
}
