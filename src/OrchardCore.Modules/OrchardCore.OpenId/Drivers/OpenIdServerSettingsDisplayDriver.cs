using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.OpenId.Services;
using OrchardCore.OpenId.Settings;
using OrchardCore.OpenId.ViewModels;
using static OrchardCore.OpenId.ViewModels.OpenIdServerSettingsViewModel;

namespace OrchardCore.OpenId.Drivers;

public sealed class OpenIdServerSettingsDisplayDriver : DisplayDriver<OpenIdServerSettings>
{
    private readonly IOpenIdServerService _serverService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IAuthorizationService _authorizationService;

    public OpenIdServerSettingsDisplayDriver(
        IOpenIdServerService serverService,
        IHttpContextAccessor httpContextAccessor,
        IAuthorizationService authorizationService)
    {
        _serverService = serverService;
        _httpContextAccessor = httpContextAccessor;
        _authorizationService = authorizationService;
    }

    public override async Task<IDisplayResult> EditAsync(OpenIdServerSettings settings, BuildEditorContext context)
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (!await _authorizationService.AuthorizeAsync(user, OpenIdPermissions.ManageServerSettings))
        {
            return null;
        }

        context.AddTenantReloadWarningWrapper();

        return Combine(
            Initialize<OpenIdServerSettingsViewModel>("OpenIdServerSettings_Edit", model => PopulateViewModel(settings, model))
                .Location(l => l.Zone("Content", "2").Card(OpenIdLocalizationSources.Endpoints, "10")),
            Initialize<OpenIdServerSettingsViewModel>("OpenIdServerSettings_Edit__Flows", model => PopulateViewModel(settings, model))
                .Location(l => l.Zone("Content", "2.1").Card(OpenIdLocalizationSources.Flows, "20")),
            Initialize<OpenIdServerSettingsViewModel>("OpenIdServerSettings_Edit__Requirements", model => PopulateViewModel(settings, model))
                .Location(l => l.Zone("Content", "2.2").Card(OpenIdLocalizationSources.ClientRequirements, "30")),
            Initialize<OpenIdServerSettingsViewModel>("OpenIdServerSettings_Edit__Certificates", async model =>
            {
                PopulateViewModel(settings, model);

                foreach (var (certificate, location, name) in await _serverService.GetAvailableCertificatesAsync())
                {
                    model.AvailableCertificates.Add(new CertificateInfo
                    {
                        StoreLocation = location,
                        StoreName = name,
                        FriendlyName = certificate.FriendlyName,
                        Issuer = certificate.Issuer,
                        Subject = certificate.Subject,
                        NotBefore = certificate.NotBefore,
                        NotAfter = certificate.NotAfter,
                        ThumbPrint = certificate.Thumbprint,
                        HasPrivateKey = certificate.HasPrivateKey,
                        Archived = certificate.Archived,
                    });
                }
            }).Location(l => l.Zone("Content", "2.3").Card(OpenIdLocalizationSources.Certificates, "40")),
            Initialize<OpenIdServerSettingsViewModel>("OpenIdServerSettings_Edit__Advanced", model => PopulateViewModel(settings, model))
                .Location(l => l.Zone("Content", "2.4").Card(OpenIdLocalizationSources.Advanced, "50"))
        );
    }

    public override async Task<IDisplayResult> UpdateAsync(OpenIdServerSettings settings, UpdateEditorContext context)
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (!await _authorizationService.AuthorizeAsync(user, OpenIdPermissions.ManageServerSettings))
        {
            return null;
        }

        var model = new OpenIdServerSettingsViewModel();
        await context.Updater.TryUpdateModelAsync(model, Prefix);

        settings.AccessTokenFormat = model.AccessTokenFormat;
        settings.Authority = !string.IsNullOrEmpty(model.Authority) ? new Uri(model.Authority, UriKind.Absolute) : null;

        settings.EncryptionCertificateStoreLocation = model.EncryptionCertificateStoreLocation;
        settings.EncryptionCertificateStoreName = model.EncryptionCertificateStoreName;
        settings.EncryptionCertificateThumbprint = model.EncryptionCertificateThumbprint;

        settings.SigningCertificateStoreLocation = model.SigningCertificateStoreLocation;
        settings.SigningCertificateStoreName = model.SigningCertificateStoreName;
        settings.SigningCertificateThumbprint = model.SigningCertificateThumbprint;

        settings.AuthorizationEndpointPath = model.EnableAuthorizationEndpoint ?
            new PathString("/connect/authorize") : PathString.Empty;
        settings.LogoutEndpointPath = model.EnableLogoutEndpoint ?
            new PathString("/connect/logout") : PathString.Empty;
        settings.TokenEndpointPath = model.EnableTokenEndpoint ?
            new PathString("/connect/token") : PathString.Empty;
        settings.UserinfoEndpointPath = model.EnableUserInfoEndpoint ?
            new PathString("/connect/userinfo") : PathString.Empty;
        settings.IntrospectionEndpointPath = model.EnableIntrospectionEndpoint ?
            new PathString("/connect/introspect") : PathString.Empty;
        settings.DeviceAuthorizationEndpointPath = model.EnableDeviceAuthorizationEndpoint ?
            new PathString("/connect/device") : PathString.Empty;
        settings.EndUserVerificationEndpointPath = model.EnableEndUserVerificationEndpoint ?
            new PathString("/connect/verify") : PathString.Empty;
        settings.PushedAuthorizationEndpointPath = model.EnablePushedAuthorizationEndpoint ?
            new PathString("/connect/par") : PathString.Empty;
        settings.RevocationEndpointPath = model.EnableRevocationEndpoint ?
            new PathString("/connect/revoke") : PathString.Empty;

        settings.AllowAuthorizationCodeFlow = model.AllowAuthorizationCodeFlow;
        settings.AllowClientCredentialsFlow = model.AllowClientCredentialsFlow;
        settings.AllowDeviceAuthorizationFlow = model.AllowDeviceAuthorizationFlow;
        settings.AllowHybridFlow = model.AllowHybridFlow;
        settings.AllowImplicitFlow = model.AllowImplicitFlow;
        settings.AllowPasswordFlow = model.AllowPasswordFlow;
        settings.AllowRefreshTokenFlow = model.AllowRefreshTokenFlow;

        settings.DisableAccessTokenEncryption = model.DisableAccessTokenEncryption;
        settings.DisableRollingRefreshTokens = model.DisableRollingRefreshTokens;
        settings.UseReferenceAccessTokens = model.UseReferenceAccessTokens;
        settings.RequireProofKeyForCodeExchange = model.RequireProofKeyForCodeExchange;
        settings.RequirePushedAuthorizationRequests = model.RequirePushedAuthorizationRequests;
        settings.RequireEndSessionConfirmation = model.RequireEndSessionConfirmation;

        return await EditAsync(settings, context);
    }

    private static void PopulateViewModel(OpenIdServerSettings settings, OpenIdServerSettingsViewModel model)
    {
        model.AccessTokenFormat = settings.AccessTokenFormat;
        model.Authority = settings.Authority?.AbsoluteUri;

        model.EncryptionCertificateStoreLocation = settings.EncryptionCertificateStoreLocation;
        model.EncryptionCertificateStoreName = settings.EncryptionCertificateStoreName;
        model.EncryptionCertificateThumbprint = settings.EncryptionCertificateThumbprint;

        model.SigningCertificateStoreLocation = settings.SigningCertificateStoreLocation;
        model.SigningCertificateStoreName = settings.SigningCertificateStoreName;
        model.SigningCertificateThumbprint = settings.SigningCertificateThumbprint;

        model.EnableAuthorizationEndpoint = settings.AuthorizationEndpointPath.HasValue;
        model.EnableLogoutEndpoint = settings.LogoutEndpointPath.HasValue;
        model.EnableTokenEndpoint = settings.TokenEndpointPath.HasValue;
        model.EnableUserInfoEndpoint = settings.UserinfoEndpointPath.HasValue;
        model.EnableIntrospectionEndpoint = settings.IntrospectionEndpointPath.HasValue;
        model.EnableDeviceAuthorizationEndpoint = settings.DeviceAuthorizationEndpointPath.HasValue;
        model.EnableEndUserVerificationEndpoint = settings.EndUserVerificationEndpointPath.HasValue;
        model.EnablePushedAuthorizationEndpoint = settings.PushedAuthorizationEndpointPath.HasValue;
        model.EnableRevocationEndpoint = settings.RevocationEndpointPath.HasValue;

        model.AllowAuthorizationCodeFlow = settings.AllowAuthorizationCodeFlow;
        model.AllowClientCredentialsFlow = settings.AllowClientCredentialsFlow;
        model.AllowDeviceAuthorizationFlow = settings.AllowDeviceAuthorizationFlow;
        model.AllowHybridFlow = settings.AllowHybridFlow;
        model.AllowImplicitFlow = settings.AllowImplicitFlow;
        model.AllowPasswordFlow = settings.AllowPasswordFlow;
        model.AllowRefreshTokenFlow = settings.AllowRefreshTokenFlow;

        model.DisableAccessTokenEncryption = settings.DisableAccessTokenEncryption;
        model.DisableRollingRefreshTokens = settings.DisableRollingRefreshTokens;
        model.UseReferenceAccessTokens = settings.UseReferenceAccessTokens;
        model.RequireProofKeyForCodeExchange = settings.RequireProofKeyForCodeExchange;
        model.RequirePushedAuthorizationRequests = settings.RequirePushedAuthorizationRequests;
        model.RequireEndSessionConfirmation = settings.RequireEndSessionConfirmation;
    }
}
