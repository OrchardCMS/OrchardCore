using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Environment.Shell;
using OrchardCore.OpenId.Configuration;
using OrchardCore.OpenId.Services;
using OrchardCore.OpenId.Settings;
using OrchardCore.Secrets;

namespace OrchardCore.OpenId.Drivers;

/// <summary>
/// Lets the client secrets kept in the OpenID Connect clients be moved to secrets.
/// </summary>
public sealed class OpenIdClientSecretMigrationDisplayDriver : DisplayDriver<SecretMigration>
{
    private readonly IOpenIdClientRegistrationService _registrationService;
    private readonly ISecretManager _secretManager;
    private readonly IDataProtectionProvider _dataProtectionProvider;
    private readonly IShellReleaseManager _shellReleaseManager;
    private readonly IAuthorizationService _authorizationService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    internal readonly IStringLocalizer S;

    public OpenIdClientSecretMigrationDisplayDriver(
        IOpenIdClientRegistrationService registrationService,
        ISecretManager secretManager,
        IDataProtectionProvider dataProtectionProvider,
        IShellReleaseManager shellReleaseManager,
        IAuthorizationService authorizationService,
        IHttpContextAccessor httpContextAccessor,
        IStringLocalizer<OpenIdClientSecretMigrationDisplayDriver> stringLocalizer)
    {
        _registrationService = registrationService;
        _secretManager = secretManager;
        _dataProtectionProvider = dataProtectionProvider;
        _shellReleaseManager = shellReleaseManager;
        _authorizationService = authorizationService;
        _httpContextAccessor = httpContextAccessor;
        S = stringLocalizer;
    }

    // Several drivers edit the same migration, so each one binds its own fields.
    protected override void BuildPrefix(SecretMigration model, string htmlFieldPrefix)
    {
        base.BuildPrefix(model, htmlFieldPrefix);
        Prefix += ".OpenIdClient";
    }

    public override async Task<IDisplayResult> EditAsync(SecretMigration migration, BuildEditorContext context)
    {
        var registrations = (await _registrationService.GetRegistrationsAsync()).Where(CanMigrate).ToArray();

        if (registrations.Length == 0 || !await AuthorizeAsync())
        {
            return null;
        }

        // One item per client, each bound to its own fields.
        return Combine(registrations
            .OrderBy(registration => registration.DisplayName ?? registration.Name, StringComparer.OrdinalIgnoreCase)
            .Select(registration => Initialize<SecretMigrationItemViewModel>("SecretMigrationItem_Edit", model =>
            {
                model.Group = S["OpenID Connect"];
                model.DisplayName = S["Client secret of '{0}'", registration.DisplayName ?? registration.Name];
                model.SecretName = GetSecretName(registration.Name);
            })
            .Prefix(GetPrefix(registration.Name))
            .Differentiator($"OpenIdClient-{registration.Name}")
            .Location("Content")));
    }

    public override async Task<IDisplayResult> UpdateAsync(SecretMigration migration, UpdateEditorContext context)
    {
        var registrations = (await _registrationService.GetRegistrationsAsync()).Where(CanMigrate).ToArray();

        if (registrations.Length == 0 || !await AuthorizeAsync())
        {
            return null;
        }

        var protector = _dataProtectionProvider.CreateProtector(nameof(OpenIdClientConfiguration));

        foreach (var name in registrations.Select(registration => registration.Name))
        {
            var model = new SecretMigrationItemViewModel();
            await context.Updater.TryUpdateModelAsync(model, GetPrefix(name));

            if (!model.Migrate || await _registrationService.LoadRegistrationAsync(name) is not { } registration)
            {
                continue;
            }

            // The client references the secret once every selected credential is saved.
            await migration.MoveToSecretAsync(
                _secretManager,
                protector,
                registration.ClientSecret,
                model.SecretName,
                S["OpenID Connect: client secret of '{0}'", registration.DisplayName ?? registration.Name],
                async secretName =>
                {
                    registration.ClientSecretSecretName = secretName;
                    registration.ClientSecret = null;

                    await _registrationService.UpdateRegistrationAsync(registration);

                    // The clients are read when the tenant builds its options.
                    _shellReleaseManager.RequestRelease();
                });
        }

        return await EditAsync(migration, context);
    }

    private string GetPrefix(string name)
        => $"{Prefix}.{name}";

    // The client created from the former client settings keeps the name of their secret.
    private static string GetSecretName(string name)
        => string.Equals(name, OpenIdConstants.Client.DefaultProviderName, StringComparison.OrdinalIgnoreCase)
            ? OpenIdConstants.SecretNames.ClientSecret
            : $"{OpenIdConstants.SecretNames.ClientSecret}.{name}";

    private static bool CanMigrate(OpenIdClientSettings settings)
        => !string.IsNullOrWhiteSpace(settings?.ClientSecret) && string.IsNullOrWhiteSpace(settings.ClientSecretSecretName);

    private Task<bool> AuthorizeAsync()
        => _authorizationService.AuthorizeAsync(_httpContextAccessor.HttpContext?.User, OpenIdPermissions.ManageClientSettings);
}
