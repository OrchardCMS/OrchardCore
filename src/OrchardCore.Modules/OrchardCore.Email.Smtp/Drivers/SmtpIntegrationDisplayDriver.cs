using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Email.Smtp.Services;
using OrchardCore.Email.Smtp.ViewModels;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Drivers;
using OrchardCore.Integrations.Models;
using OrchardCore.Modules;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.Secrets;

namespace OrchardCore.Email.Smtp.Drivers;

/// <summary>
/// Edits the <see cref="SmtpSettings"/> of SMTP integrations.
/// </summary>
[Feature(SmtpIntegrationConstants.UIFeatureId)]
internal sealed class SmtpIntegrationDisplayDriver : IntegrationProviderDisplayDriver<SmtpSettings>
{
    private readonly IEmailAddressValidator _emailValidator;

    internal readonly IStringLocalizer S;

    public SmtpIntegrationDisplayDriver(
        IEmailAddressValidator emailAddressValidator,
        IServiceProvider serviceProvider,
        IStringLocalizer<SmtpIntegrationDisplayDriver> stringLocalizer)
        : base(SmtpIntegrationConstants.ProviderName, serviceProvider)
    {
        _emailValidator = emailAddressValidator;
        S = stringLocalizer;
    }

    protected override IDisplayResult EditSettings(Integration integration, SmtpSettings settings, BuildEditorContext context)
    {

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
                .Location(l => l.Zone("Content", "5").Card(EmailSmtpLocalizationSources.Sender, "10")),
            Initialize<SmtpSettingsViewModel>("SmtpSettingsNetwork_Edit", Populate)
                .Location(l => l.Zone("Content", "5").Card(EmailSmtpLocalizationSources.NetworkDelivery, "20")),
            Initialize<SmtpSettingsViewModel>("SmtpSettingsPickupDirectory_Edit", Populate)
                .Location(l => l.Zone("Content", "5").Card(EmailSmtpLocalizationSources.PickupDirectory, "30")));
    }

    protected override async Task UpdateSettingsAsync(Integration integration, SmtpSettings settings, UpdateEditorContext context)
    {
        var model = new SmtpSettingsViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        if (string.IsNullOrEmpty(model.DefaultSender))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.DefaultSender), S["The default sender is a required field."]);
        }
        else if (!_emailValidator.Validate(model.DefaultSender))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.DefaultSender), S["The default sender is invalid."]);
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

        var password = await UpdateCredentialAsync(model.Password, context, nameof(model.Password), SmtpIntegrationConstants.ProtectorName, settings.Password, settings.PasswordSecretName);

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
    }
}
