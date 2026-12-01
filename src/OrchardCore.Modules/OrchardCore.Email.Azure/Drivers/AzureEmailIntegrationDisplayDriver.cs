using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Email.Azure.ViewModels;
using OrchardCore.Entities;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Models;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.Secrets;

namespace OrchardCore.Email.Azure.Drivers;

/// <summary>
/// Edits the <see cref="AzureEmailSettings"/> of Azure Communication Services email integrations.
/// </summary>
internal sealed class AzureEmailIntegrationDisplayDriver : DisplayDriver<Integration>
{
    private readonly IEmailAddressValidator _emailValidator;
    private readonly IDataProtectionProvider _dataProtectionProvider;
    private readonly IServiceProvider _serviceProvider;

    internal readonly IStringLocalizer S;

    public AzureEmailIntegrationDisplayDriver(
        IEmailAddressValidator emailValidator,
        IDataProtectionProvider dataProtectionProvider,
        IServiceProvider serviceProvider,
        IStringLocalizer<AzureEmailIntegrationDisplayDriver> stringLocalizer)
    {
        _emailValidator = emailValidator;
        _dataProtectionProvider = dataProtectionProvider;
        _serviceProvider = serviceProvider;
        S = stringLocalizer;
    }

    // Every driver of the integration editor shares its prefix, so the settings are bound under their own name.
    protected override void BuildPrefix(Integration model, string htmlFieldPrefix)
    {
        base.BuildPrefix(model, htmlFieldPrefix);
        Prefix += "." + nameof(AzureEmailSettings);
    }

    public override IDisplayResult Edit(Integration integration, BuildEditorContext context)
    {
        if (!IsAzureEmailIntegration(integration))
        {
            return null;
        }

        var settings = integration.GetOrCreate<AzureEmailSettings>();

        return Initialize<AzureEmailSettingsViewModel>("AzureEmailSettings_Edit", model =>
        {
            model.DefaultSender = settings.DefaultSender;
            model.ConnectionString = SecretInputViewModel.Create(settings.ConnectionString, settings.ConnectionStringSecretName);
            model.ConnectionStringSecretName = IntegrationSecretNames.Suggest(AzureEmailConstants.SecretNamePrefix, integration.Name, nameof(AzureEmailSettings.ConnectionString));
        }).Location(l => l.Zone("Content", "5").Card(S["Azure Communication Services"], "10"));
    }

    public override async Task<IDisplayResult> UpdateAsync(Integration integration, UpdateEditorContext context)
    {
        if (!IsAzureEmailIntegration(integration))
        {
            return null;
        }

        var settings = integration.GetOrCreate<AzureEmailSettings>();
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

        var connectionString = await model.ConnectionString.UpdateAsync(new SecretInputUpdateContext(
            _serviceProvider,
            _dataProtectionProvider.CreateProtector(AzureEmailConstants.ProtectorName),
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
        settings.DefaultSender = model.DefaultSender;

        integration.Put(settings);

        return Edit(integration, context);
    }

    private static bool IsAzureEmailIntegration(Integration integration)
        => string.Equals(integration.ProviderName, AzureEmailConstants.ProviderName, StringComparison.Ordinal);
}
