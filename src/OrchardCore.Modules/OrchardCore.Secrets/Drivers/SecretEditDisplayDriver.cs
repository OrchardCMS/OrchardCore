using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Localization;
using OrchardCore.Secrets.ViewModels;

namespace OrchardCore.Secrets.Drivers;

/// <summary>
/// Builds the editor of a secret, whose fields are grouped in cards by their placement.
/// </summary>
internal sealed class SecretEditDisplayDriver : DisplayDriver<SecretEditViewModel>
{
    public override IDisplayResult Edit(SecretEditViewModel model, BuildEditorContext context)
    {
        // The card of the value is named after what the secret keeps.
        var valueCardName = model.SecretType switch
        {
            nameof(RsaKeySecret) => SecretsLocalizationSources.Key,
            nameof(X509Secret) => SecretsLocalizationSources.Certificate,
            _ => SecretsLocalizationSources.Value,
        };

        return Combine(
            View("SecretEditGeneral_Edit", model)
                .Location(l => l.Zone("Content", "1").Card(CommonLocalizationSources.General, "10")),
            View("SecretEditValue_Edit", model)
                .Location(l => l.Zone("Content", "2").Card(valueCardName, "20")));
    }

    public override async Task<IDisplayResult> UpdateAsync(SecretEditViewModel model, UpdateEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(model, Prefix,
            m => m.Name,
            m => m.Store,
            m => m.Description,
            m => m.ExpiresUtc,
            m => m.TextValue,
            m => m.RsaKeySize,
            m => m.X509Source,
            m => m.X509CertificatePem,
            m => m.X509PrivateKeyPem,
            m => m.X509StoreLocation,
            m => m.X509StoreName,
            m => m.X509Thumbprint);

        return Edit(model, context);
    }

    // The fields keep the names the page posts, which the controller validates and the script of the page selects.
    protected override void BuildPrefix(SecretEditViewModel model, string htmlFieldPrefix)
    {
        Prefix = htmlFieldPrefix ?? string.Empty;
    }
}
