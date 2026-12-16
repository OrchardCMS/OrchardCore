using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Drivers;
using OrchardCore.Integrations.Models;
using OrchardCore.Modules;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.ReCaptcha.Configuration;
using OrchardCore.ReCaptcha.ViewModels;
using OrchardCore.Secrets;

namespace OrchardCore.ReCaptcha.Drivers;

/// <summary>
/// Edits the <see cref="ReCaptchaSettings"/> of the Google reCAPTCHA integration.
/// </summary>
[Feature(ReCaptchaIntegrationConstants.UIFeatureId)]
internal sealed class ReCaptchaIntegrationDisplayDriver : IntegrationProviderDisplayDriver<ReCaptchaSettings>
{
    internal readonly IStringLocalizer S;

    public ReCaptchaIntegrationDisplayDriver(
        IServiceProvider serviceProvider,
        IStringLocalizer<ReCaptchaIntegrationDisplayDriver> stringLocalizer)
        : base(ReCaptchaIntegrationConstants.ProviderName, serviceProvider)
    {
        S = stringLocalizer;
    }

    protected override IDisplayResult EditSettings(Integration integration, ReCaptchaSettings settings, BuildEditorContext context)
        => Initialize<ReCaptchaSettingsViewModel>("ReCaptchaSettings_Edit", model =>
        {
            model.SiteKey = settings.SiteKey;
            model.SecretKey = SecretInputViewModel.Create(settings.SecretKey, settings.SecretKeySecretName);
            model.SecretKeySecretName = IntegrationSecretNames.Suggest(ReCaptchaIntegrationConstants.SecretNamePrefix, integration.Name, nameof(ReCaptchaSettings.SecretKey));
        }).Location(l => l.Zone("Content", "5").Card(ReCaptchaLocalizationSources.Keys, "10"));

    protected override async Task UpdateSettingsAsync(Integration integration, ReCaptchaSettings settings, UpdateEditorContext context)
    {
        var model = new ReCaptchaSettingsViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        if (string.IsNullOrWhiteSpace(model.SiteKey))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.SiteKey), S["The site key is required."]);
        }

        var secretKey = await UpdateCredentialAsync(model.SecretKey, context, nameof(model.SecretKey), ReCaptchaIntegrationConstants.ProtectorName, settings.SecretKey, settings.SecretKeySecretName);

        if (secretKey.Succeeded)
        {
            if (string.IsNullOrEmpty(secretKey.ProtectedValue) && string.IsNullOrEmpty(secretKey.SecretName))
            {
                context.Updater.ModelState.AddModelError(Prefix, nameof(model.SecretKey), S["The secret key is required."]);
            }
            else
            {
                settings.SecretKey = secretKey.ProtectedValue;
                settings.SecretKeySecretName = secretKey.SecretName;
            }
        }

        settings.SiteKey = model.SiteKey?.Trim();
    }
}
