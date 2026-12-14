using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Email.Azure.ViewModels;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Drivers;
using OrchardCore.Integrations.Models;
using OrchardCore.Modules;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.Secrets;

namespace OrchardCore.Email.Azure.Drivers;

/// <summary>
/// Edits the <see cref="AzureEmailSettings"/> of Azure Communication Services email integrations.
/// </summary>
[Feature(AzureEmailConstants.UIFeatureId)]
internal sealed class AzureEmailIntegrationDisplayDriver : IntegrationProviderDisplayDriver<AzureEmailSettings>
{
    private readonly IEmailAddressValidator _emailValidator;

    internal readonly IStringLocalizer S;

    public AzureEmailIntegrationDisplayDriver(
        IEmailAddressValidator emailValidator,
        IServiceProvider serviceProvider,
        IStringLocalizer<AzureEmailIntegrationDisplayDriver> stringLocalizer)
        : base(AzureEmailConstants.ProviderName, serviceProvider)
    {
        _emailValidator = emailValidator;
        S = stringLocalizer;
    }

    protected override IDisplayResult EditSettings(Integration integration, AzureEmailSettings settings, BuildEditorContext context)
        => Initialize<AzureEmailSettingsViewModel>("AzureEmailSettings_Edit", model =>
        {
            model.DefaultSender = settings.DefaultSender;
            model.ConnectionString = SecretInputViewModel.Create(settings.ConnectionString, settings.ConnectionStringSecretName);
            model.ConnectionStringSecretName = IntegrationSecretNames.Suggest(AzureEmailConstants.SecretNamePrefix, integration.Name, nameof(AzureEmailSettings.ConnectionString));
        }).Location(l => l.Zone("Content", "5").Card(EmailAzureLocalizationSources.AzureCommunicationServices, "10"));

    protected override async Task UpdateSettingsAsync(Integration integration, AzureEmailSettings settings, UpdateEditorContext context)
    {
        var model = new AzureEmailSettingsViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        if (string.IsNullOrEmpty(model.DefaultSender))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.DefaultSender), S["The Default Sender is a required field."]);
        }
        else if (!_emailValidator.Validate(model.DefaultSender))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.DefaultSender), S["The Default Sender is invalid."]);
        }

        var connectionString = await UpdateCredentialAsync(model.ConnectionString, context, nameof(model.ConnectionString), AzureEmailConstants.ProtectorName, settings.ConnectionString, settings.ConnectionStringSecretName);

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
        settings.DefaultSender = model.DefaultSender;
    }
}
