using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Localization;
using OrchardCore.OpenId.Services;
using OrchardCore.OpenId.Settings;
using OrchardCore.OpenId.ViewModels;

namespace OrchardCore.OpenId.Drivers;

/// <summary>
/// Builds the row of the <c>OpenIdClientRegistrations</c> admin list and the editor of an OpenID Connect client. The
/// default client, kept in the site settings, has no name field and the default callback paths.
/// </summary>
public sealed class OpenIdClientRegistrationDisplayDriver : DisplayDriver<OpenIdClientRegistration>
{
    private readonly IOpenIdClientRegistrationService _registrationService;
    private readonly IOpenIdClientService _clientService;
    private readonly IDataProtectionProvider _dataProtectionProvider;
    private readonly IServiceProvider _serviceProvider;

    internal readonly IStringLocalizer S;

    public OpenIdClientRegistrationDisplayDriver(
        IOpenIdClientRegistrationService registrationService,
        IOpenIdClientService clientService,
        IDataProtectionProvider dataProtectionProvider,
        IServiceProvider serviceProvider,
        IStringLocalizer<OpenIdClientRegistrationDisplayDriver> stringLocalizer)
    {
        _registrationService = registrationService;
        _clientService = clientService;
        _dataProtectionProvider = dataProtectionProvider;
        _serviceProvider = serviceProvider;
        S = stringLocalizer;
    }

    public override Task<IDisplayResult> DisplayAsync(OpenIdClientRegistration registration, BuildDisplayContext context)
    {
        return CombineAsync(
            View("OpenIdClientRegistration_Fields_SummaryAdmin", registration)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Content:1")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "DisplayName:1"),
            View("OpenIdClientRegistration_DefaultTags_SummaryAdmin", registration)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Tags:5")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Name:5"),
            View("OpenIdClientRegistration_DefaultMeta_SummaryAdmin", registration)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Meta:5")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Authority:5"),
            View("OpenIdClientRegistration_Buttons_SummaryAdmin", registration)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Actions:5")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Actions:5")
        );
    }

    public override IDisplayResult Edit(OpenIdClientRegistration registration, BuildEditorContext context)
    {
        // The default client keeps the callback paths of the Microsoft OpenID Connect handler, and its name can't change.
        if (!context.IsNew && registration.IsDefault)
        {
            return Combine(OpenIdClientSettingsEditor.BuildEditorShapes(
                this,
                registration,
                _serviceProvider,
                "2",
                $"/{OpenIdConstants.Client.DefaultCallbackPath}",
                $"/{OpenIdConstants.Client.DefaultSignedOutCallbackPath}"));
        }

        var name = Initialize<OpenIdClientRegistrationNameViewModel>("OpenIdClientRegistrationName_Edit", model =>
        {
            model.Name = registration.Name;
            model.IsNew = context.IsNew;
        }).Location(l => l.Zone("Content", "1").Card(CommonLocalizationSources.General, "10"));

        // The callback paths of a registration default to paths suffixed with its name.
        var suffix = context.IsNew ? "{name}" : registration.Name;

        return Combine(OpenIdClientSettingsEditor.BuildEditorShapes(
            this,
            registration,
            _serviceProvider,
            "2",
            $"/{OpenIdConstants.Client.DefaultCallbackPath}-{suffix}",
            $"/{OpenIdConstants.Client.DefaultSignedOutCallbackPath}-{suffix}").Prepend(name));
    }

    public override async Task<IDisplayResult> UpdateAsync(OpenIdClientRegistration registration, UpdateEditorContext context)
    {
        // The name is the authentication scheme of the registration and the login provider of the linked
        // user accounts, so it can only be set when the registration is created.
        string originalName = null;

        if (context.IsNew)
        {
            var nameModel = new OpenIdClientRegistrationNameViewModel();
            await context.Updater.TryUpdateModelAsync(nameModel, Prefix);
            registration.Name = nameModel.Name?.Trim();
        }
        else
        {
            originalName = registration.Name;
        }

        var model = new OpenIdClientSettingsViewModel();
        await context.Updater.TryUpdateModelAsync(model, Prefix);

        await OpenIdClientSettingsEditor.UpdateAsync(
            model,
            registration,
            context.Updater.ModelState,
            Prefix,
            _serviceProvider,
            _dataProtectionProvider,
            S);

        // The default client is validated as the client settings of the site were, without a required display name.
        OpenIdClientSettingsEditor.AddErrors(
            !context.IsNew && registration.IsDefault
                ? await _clientService.ValidateSettingsAsync(registration)
                : await _registrationService.ValidateRegistrationAsync(registration, originalName),
            context.Updater.ModelState,
            Prefix);

        return Edit(registration, context);
    }
}
