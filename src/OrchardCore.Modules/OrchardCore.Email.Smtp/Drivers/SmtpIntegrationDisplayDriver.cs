using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Email.Smtp.Services;
using OrchardCore.Email.Smtp.ViewModels;
using OrchardCore.Entities;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Models;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.Secrets;

namespace OrchardCore.Email.Smtp.Drivers;

/// <summary>
/// Edits the <see cref="SmtpSettings"/> of SMTP integrations.
/// </summary>
internal sealed class SmtpIntegrationDisplayDriver : DisplayDriver<Integration>
{
    private readonly IEmailAddressValidator _emailValidator;
    private readonly IDataProtectionProvider _dataProtectionProvider;
    private readonly IServiceProvider _serviceProvider;

    internal readonly IStringLocalizer S;

    public SmtpIntegrationDisplayDriver(
        IEmailAddressValidator emailAddressValidator,
        IDataProtectionProvider dataProtectionProvider,
        IServiceProvider serviceProvider,
        IStringLocalizer<SmtpIntegrationDisplayDriver> stringLocalizer)
    {
        _emailValidator = emailAddressValidator;
        _dataProtectionProvider = dataProtectionProvider;
        _serviceProvider = serviceProvider;
        S = stringLocalizer;
    }

    // Every driver of the integration editor shares its prefix, so the settings are bound under their own name.
    protected override void BuildPrefix(Integration model, string htmlFieldPrefix)
    {
        base.BuildPrefix(model, htmlFieldPrefix);
        Prefix += "." + nameof(SmtpSettings);
    }

    public override IDisplayResult Edit(Integration integration, BuildEditorContext context)
    {
        if (!IsSmtpIntegration(integration))
        {
            return null;
        }

        var settings = integration.GetOrCreate<SmtpSettings>();

        void Populate(SmtpSettingsViewModel model)
        {
            model.DefaultSender = settings.DefaultSender;
            model.DeliveryMethod = settings.DeliveryMethod;
            model.PickupDirectoryLocation = string.IsNullOrWhiteSpace(settings.PickupDirectoryLocation)
                ? SmtpPickupDirectoryResolver.DefaultPickupDirectoryLocation
                : settings.PickupDirectoryLocation;
            model.Host = settings.Host;
            model.Port = settings.Port;
            model.ProxyHost = settings.ProxyHost;
            model.ProxyPort = settings.ProxyPort;
            model.EncryptionMethod = settings.EncryptionMethod;
            model.AutoSelectEncryption = context.IsNew || settings.AutoSelectEncryption;
            model.RequireCredentials = settings.RequireCredentials;
            model.UseDefaultCredentials = settings.UseDefaultCredentials;
            model.UserName = settings.UserName;
            model.Password = SecretInputViewModel.Create(settings.Password, settings.PasswordSecretName);
            model.PasswordSecretName = IntegrationSecretNames.Suggest(SmtpIntegrationConstants.SecretNamePrefix, integration.Name, nameof(SmtpSettings.Password));
            model.IgnoreInvalidSslCertificate = settings.IgnoreInvalidSslCertificate;
        }

        // The cards of the delivery methods that aren't selected are hidden by the 'smtp-settings' script.
        return Combine(
            Initialize<SmtpSettingsViewModel>("SmtpSettings_Edit", Populate)
                .Location(l => l.Zone("Content", "5").Card(S["Sender"], "10")),
            Initialize<SmtpSettingsViewModel>("SmtpSettingsNetwork_Edit", Populate)
                .Location(l => l.Zone("Content", "5").Card(S["Network delivery"], "20")),
            Initialize<SmtpSettingsViewModel>("SmtpSettingsPickupDirectory_Edit", Populate)
                .Location(l => l.Zone("Content", "5").Card(S["Pickup directory"], "30")));
    }

    public override async Task<IDisplayResult> UpdateAsync(Integration integration, UpdateEditorContext context)
    {
        if (!IsSmtpIntegration(integration))
        {
            return null;
        }

        var settings = integration.GetOrCreate<SmtpSettings>();
        var model = new SmtpSettingsViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        if (string.IsNullOrEmpty(model.DefaultSender))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.DefaultSender), S["The Default Sender is a required field."]);
        }
        else if (!_emailValidator.Validate(model.DefaultSender))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.DefaultSender), S["The Default Sender is invalid."]);
        }

        if (model.DeliveryMethod == SmtpDeliveryMethod.Network
            && string.IsNullOrWhiteSpace(model.Host))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.Host), S["The {0} field is required.", "Host name"]);
        }
        else if (model.DeliveryMethod == SmtpDeliveryMethod.SpecifiedPickupDirectory
            && !SmtpPickupDirectoryResolver.IsValidPickupDirectoryLocation(model.PickupDirectoryLocation))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.PickupDirectoryLocation), S["The pickup directory location is invalid."]);
        }

        var password = await model.Password.UpdateAsync(new SecretInputUpdateContext(
            _serviceProvider,
            _dataProtectionProvider.CreateProtector(SmtpIntegrationConstants.ProtectorName),
            context.Updater.ModelState,
            $"{Prefix}.{nameof(model.Password)}")
        {
            ProtectedValue = settings.Password,
            SecretName = settings.PasswordSecretName,
        });

        if (password.Succeeded)
        {
            settings.Password = password.ProtectedValue;
            settings.PasswordSecretName = password.SecretName;
        }

        // The integration is enabled or disabled as a whole, so the settings don't keep a state of their own.
        settings.IsEnabled = null;
        settings.DefaultSender = model.DefaultSender;
        settings.Host = model.Host;
        settings.Port = model.Port;
        settings.AutoSelectEncryption = model.AutoSelectEncryption;
        settings.RequireCredentials = model.RequireCredentials;
        settings.UseDefaultCredentials = model.UseDefaultCredentials;
        settings.EncryptionMethod = model.EncryptionMethod;
        settings.UserName = model.UserName;
        settings.ProxyHost = model.ProxyHost;
        settings.ProxyPort = model.ProxyPort;
        settings.IgnoreInvalidSslCertificate = model.IgnoreInvalidSslCertificate;
        settings.DeliveryMethod = model.DeliveryMethod;
        settings.PickupDirectoryLocation = string.IsNullOrWhiteSpace(model.PickupDirectoryLocation)
            ? SmtpPickupDirectoryResolver.DefaultPickupDirectoryLocation
            : model.PickupDirectoryLocation;

        integration.Put(settings);

        return Edit(integration, context);
    }

    private static bool IsSmtpIntegration(Integration integration)
        => string.Equals(integration.ProviderName, SmtpIntegrationConstants.ProviderName, StringComparison.Ordinal);
}
