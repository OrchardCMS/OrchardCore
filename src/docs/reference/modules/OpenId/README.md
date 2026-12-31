---
features:
  OrchardCore.OpenId: OpenID Connect Core Services
  OrchardCore.OpenId.Client: OpenID Connect Client Integration
  OrchardCore.OpenId.Management: OpenID Connect Management UI
  OrchardCore.OpenId.Server: OpenID Connect Authorization Server
  OrchardCore.OpenId.Secrets: OpenID Connect Secrets
  OrchardCore.OpenId.Validation: OpenID Connect Token Validation
---

# OpenID

## OpenID Connect module

`OrchardCore.OpenId` provides robust OpenID Connect functionality, enabling Orchard Core to act as an OpenID Connect server and client. The following features are available:

- **OpenID Connect Core Services**
- **OpenID Connect Authorization Server**
- **OpenID Connect Management UI**
- **OpenID Connect Authorization Server**
- **OpenID Connect Client Integration**
- **OpenID Connect Secrets**

## Core OpenID Connect services

This feature provides the essential services that underpin all other OpenID Connect features within Orchard Core. It includes fundamental components needed for secure communication, token handling, and user authentication.

## OpenID Connect management UI

Adds a management interface to the Orchard Core admin dashboard, enabling users to manage OpenID Connect applications, define and modify scopes, and configure application permissions through a user-friendly UI.

## OpenID Connect authorization server

Allows Orchard Core to function as an OpenID Connect authorization server, also referred to as an identity provider (IdP). This feature enables authentication and the issuance of tokens, conforming to OpenID Connect and OAuth 2.0 standards.

Key points:
- Orchard Core can serve as a centralized identity provider, allowing external applications to authenticate users and manage access control.
- Powered by the [`OpenIddict`](https://github.com/openiddict/openiddict-core) library, this feature supports token-based authentication without requiring an external identity provider.
- The authorization server takes care of validating the access tokens received by the `/connect/userinfo` API endpoint, so you don't need to enable the token validation feature for the current tenant.
- To validate issued tokens, ensure the 'OpenID Connect Token Validation' feature is activated.

Supported flows include:
- [Authorization Code Flow](http://openid.net/specs/openid-connect-core-1_0.html)
- [Implicit Flow](http://openid.net/specs/openid-connect-core-1_0.html)
- [Hybrid Flow](http://openid.net/specs/openid-connect-core-1_0.html)
- [Client Credentials Grant](https://tools.ietf.org/html/rfc6749)
- [Resource Owner Password Grant](https://tools.ietf.org/html/rfc6749)

## OpenID Connect secrets

The optional `OrchardCore.OpenId.Secrets` feature is included in the `OrchardCore.OpenId` module. It depends on `OrchardCore.OpenId.Server` and `OrchardCore.Secrets` and must be enabled explicitly. It allows selecting signing and encryption keys from secrets in the OpenID Connect server settings.

See [OpenID Connect Secrets](../Secrets/README.md#openid-connect-secrets-orchardcoreopenidsecrets) for setup and certificate migration details.

## OpenID Connect token validation

This feature is responsible for validating tokens issued either by Orchard Core's own OpenID Connect authorization server or by other trusted servers. It supports JSON Web Tokens (JWT) and OpenID Connect discovery, ensuring secure and reliable token validation across distributed applications.

### Configuration

Configuration can be set through the _OpenID Connect_ settings menu in the admin dashboard and also through a recipe step.

Available settings are:

- Token format:
  - Data protection: this format - enabled by default - uses non-standard opaque tokens encrypted by the ASP.NET Core Data Protection stack.
  - Json Web Token: this format uses signed JWT standard tokens. The tokens are encrypted by default but access token encryption can be turned off
to allow third-party resource servers to use the JWT tokens produced by the Orchard OpenID server.
- Authority: Orchard URL used by Orchard to act as an identity server.
- Signing certificate store location: CurrentUser/LocalMachine <https://msdn.microsoft.com/en-us/library/system.security.cryptography.x509certificates.storelocation(v=vs.110).aspx>
- Signing certificate store name: AddressBook/AuthRootCertificateAuthority/Disallowed/My/Root/TrustedPeople/TrustedPublisher <https://msdn.microsoft.com/en-us/library/system.security.cryptography.x509certificates.storename(v=vs.110).aspx>
- Encryption certificate thumbprint: the thumbprint of the signing certificate (it is recommended to not use same certificate that is being used for SSL).
- Encryption certificate store location: CurrentUser/LocalMachine <https://msdn.microsoft.com/en-us/library/system.security.cryptography.x509certificates.storelocation(v=vs.110).aspx>
- Encryption certificate store name: AddressBook/AuthRootCertificateAuthority/Disallowed/My/Root/TrustedPeople/TrustedPublisher <https://msdn.microsoft.com/en-us/library/system.security.cryptography.x509certificates.storename(v=vs.110).aspx>
- Encryption certificate thumbprint: the thumbprint of the encryption certificate (it is recommended to not use same certificate that is being used for SSL).
- Enable Token Endpoint.
- Enable Authorization Endpoint.
- Enable Logout Endpoint.
- Enable User Info Endpoint.
- Allow password flow: It requires that the Token Endpoint is enabled. More info at <https://tools.ietf.org/html/rfc6749#section-1.3.3>
- Allow client credentials flow: It requires that the Token Endpoint is enabled. More info at <https://tools.ietf.org/html/rfc6749#section-1.3.4>
- Allow authorization code flow: It requires that the Authorization and Token Endpoints are enabled. More info at <http://openid.net/specs/openid-connect-core-1_0.html#CodeFlowAuth>
- Allow implicit flow: It requires that the Authorization Endpoint is enabled. More info at <http://openid.net/specs/openid-connect-core-1_0.html#ImplicitFlowAuth>
- Allow refresh token flow: It allows refreshing the access token using a refresh token. It can be used in combination with Password Flow, Authorization Code Flow, and Hybrid Flow. More info at <http://openid.net/specs/openid-connect-core-1_0.html#RefreshTokens>
- Require Proof Key for Code Exchange: Global setting that applies PKCE to all registered clients whether or not the 'Require PKCE' flag was set in the Application settings page.

A sample of OpenID Connect Settings recipe step:

```jsonc
{
      "name": "OpenIdServerSettings",
      "TestingModeEnabled": false,
      "AccessTokenFormat": "JsonWebToken", // JsonWebToken or DataProtection
      "Authority": "https://www.orchardproject.net",
      "SigningCertificateStoreLocation": "LocalMachine", //More info: https://msdn.microsoft.com/en-us/library/system.security.cryptography.x509certificates.storelocation(v=vs.110).aspx
      "SigningCertificateStoreName": "My", //More info: https://msdn.microsoft.com/en-us/library/system.security.cryptography.x509certificates.storename(v=vs.110).aspx
      "SigningCertificateThumbprint": "27CCA66EF38EF46CD9022431FB1FF0F2DF5CA1D7",
      "EncryptionCertificateStoreLocation": "LocalMachine",
      "EncryptionCertificateStoreName": "My",
      "EncryptionCertificateThumbprint": "BC34460ABEA2D576EA68E8FFCFEEB3F45C94FB0F",
      "EnableTokenEndpoint": true,
      "EnableAuthorizationEndpoint": false,
      "EnableIntrospectionEndpoint": false,
      "EnableLogoutEndpoint": true,
      "EnablePushedAuthorizationEndpoint": false,
      "EnableRevocationEndpoint": false,
      "EnableUserInfoEndpoint": true,
      "AllowPasswordFlow": true,
      "AllowClientCredentialsFlow": false,
      "AllowAuthorizationCodeFlow": false,
      "AllowRefreshTokenFlow": false,
      "AllowImplicitFlow": false,
      "RequireProofKeyForCodeExchange": false,
      "RequirePushedAuthorizationRequests": false,
      "RequireEndSessionConfirmation": true
}
```

The step also reads the values from a nested `OpenIdServerSettings` object, which is the format of the plans exported with the **OpenID server settings** deployment step:

```json
{
      "name": "OpenIdServerSettings",
      "OpenIdServerSettings": {
        "EnableTokenEndpoint": true,
        "AllowClientCredentialsFlow": true
      }
}
```

### OpenID Connect client integration configuration

OpenID Connect apps can be set through OpenID Connect Apps menu in the admin dashboard (through the Management Interface feature)
and also through a recipe step.

OpenID Connect apps require the following configuration.

- Id: Unique identifier.
- Client ID: Client identifier of the application. It has to be provided by a client when requesting a valid token.
- Display name: Display name associated with the current application.
- Type: There are two options:
  - Confidential: Confidential applications MUST send their client secret when communicating with the token and revocation endpoints. This guarantees that only the legit client can exchange an authorization code or get a refresh token.
  - Public: Public applications don't use client secret on their communications.
- Client secret: Client secret is a password associated with the application. It will be required when the application is configured as Confidential.
- Flows: If general OpenID Connect settings allow this flow, an app can also enable this flow.
  - Allow password flow: It requires that the Token Endpoint is enabled. More info at <https://tools.ietf.org/html/rfc6749#section-1.3.3>
  - Allow client credentials flow: It requires that the Token Endpoint is enabled. More info at <https://tools.ietf.org/html/rfc6749#section-1.3.4>
  - Allow authorization code flow: It requires that the Authorization and Token Endpoints are enabled. More info at <http://openid.net/specs/openid-connect-core-1_0.html#CodeFlowAuth>
  - Allow implicit flow: It requires that the Authorization Endpoint is enabled. More info at <http://openid.net/specs/openid-connect-core-1_0.html#ImplicitFlowAuth>
  - Allow refresh token flow: It allows refreshing the access token using a refresh token. It can be used in combination with Password Flow, Authorization Code Flow, and Hybrid Flow. More info at <http://openid.net/specs/openid-connect-core-1_0.html#RefreshTokens>
- Normalized RoleNames: This configuration is only required if Client Credentials Flow is enabled. It determines the roles assigned to the app when it is authenticated using that flow.
- Redirect options: Those options are only required when Implicit Flow, Authorization Code Flow or Allow Hybrid Flow is required.
- Logout redirect uri: logout callback URL.
- Redirect uri: callback URL.
- Skip consent: sets whether a consent form has to be completed by the user after log in.
- Advanced parameters: Allows setting additional parameters that can be sent with the authorize request. Note: The default parameters are set from the options above.
- Require PKCE: Applies PKCE for the registered application. Ensure that the client library being used supports PKCE.

A sample of OpenID Connect App recipe step:

```json
{
      "name": "openidapplication",
      "ClientId": "openidtest",
      "DisplayName": "Open Id Test",
      "Type": "Confidential",
      "ClientSecret": "MyPassword",
      "EnableTokenEndpoint": true,
      "EnableAuthorizationEndpoint": false,
      "EnableLogoutEndpoint": true,
      "EnableUserInfoEndpoint": true,
      "AllowPasswordFlow": true,
      "AllowClientCredentialsFlow": false,
      "AllowAuthorizationCodeFlow": false,
      "AllowRefreshTokenFlow": false,
      "AllowImplicitFlow": false,
      "RequireProofKeyForCodeExchange": false,
      "RequirePushedAuthorizationRequests": false
}
```

### OpenID Connect scopes configuration

Scopes can be set through OpenID Connect Scopes menu in the admin dashboard (through the Management Interface feature) and also through a recipe step.

OpenID Connect Scopes require the following configuration.

| Property             | Description                                                       |
|----------------------|-------------------------------------------------------------------|
| Name                 | Unique name of the scope.                                         |
| Display Name         | Display name associated with the current scope.                   |
| Description          | Describe how this scope is used in the system.                    |
| Tenants              | Build the audience based on tenants names.                        |
| Additional resources | Build the audience based on the space separated strings provided. |

A sample of OpenID Connect Scope recipe step:

```json
    {
      "name": "OpenIdScope",
      "Description": "A scope to provide audience for remote clients",
      "DisplayName": "External Audience Scope",
      "ScopeName": "custom_scope",
      "Resources": "my_recipient"
    }
```

### Configuring certificates

When no signing or encryption certificate is configured, the server creates its own, valid for three months, and stores them with their protected passwords in the `IdentityModel-Signing-Certificates` and `IdentityModel-Encryption-Certificates` folders of the tenant, under `App_Data/Sites/{TenantName}`. When the tenant starts and none of its certificates has more than seven days left, a new one is created. The **OpenID Cleaner** background task deletes the certificates that expired more than seven days ago.

#### Windows / IIS {#windows-iis}

Several tools are available for generating a signing certificate on Windows and/or IIS, for example:

- IIS Server Manager _(offers limited control)_
    1. Server Certificates
    2. Create Self-Signed Certificate
- PowerShell _(offers full control)_
    1. `New-SelfSignedCertificate`, for example:

```powershell
# See https://technet.microsoft.com/en-us/itpro/powershell/windows/pkiclient/new-selfsignedcertificate

New-SelfSignedCertificate `
    -Subject "connect.example.com" `
    -FriendlyName "Example.com Signing Certificate" `
    -CertStoreLocation "cert:\LocalMachine\My" `
    -KeySpec Signature `
    -KeyUsage DigitalSignature `
    -KeyUsageProperty Sign `
    -TextExtension @("2.5.29.37={text}1.3.6.1.5.5.7.3.1") `
    -KeyExportPolicy NonExportable `
    -KeyAlgorithm RSA `
    -KeyLength 4096 `
    -HashAlgorithm SHA256 `
    -NotAfter (Get-Date).AddDays(825) `
    -Provider "Microsoft Enhanced RSA and AES Cryptographic Provider"
```

**This snippet must be run as admin.** It generates a 4096-bit signing certificate, stores it in the machine store and returns the certificate's thumbprint, which you need in the OpenID Connect Settings recipe or when exporting the certificate through PowerShell. _You should update this example according to your requirements!_

In multi-node environments consider creating the certificate with `-KeyExportPolicy Exportable`, then export the certificate (PFX) to a secure location, using the MMC Certificates Snap-In or PowerShell `Export-PfxCertificate`, and subsequently import the certificate on each node as non-exportable, which is the default when using `Import-PfxCertificate`. For example:

```powershell
# See https://technet.microsoft.com/en-us/itpro/powershell/windows/pkiclient/export-pfxcertificate
# Run this on the machine where the certificate was generated:

$mypwd = ConvertTo-SecureString -String "MySecretPassword123" -Force -AsPlainText

Export-PfxCertificate -FilePath C:\securelocation\connect.example.com.pfx cert:\localMachine\my\thumbprintfromnewselfsignedcertificate -Password $mypwd

# See https://technet.microsoft.com/en-us/itpro/powershell/windows/pkiclient/import-pfxcertificate
# Run this on the target node:

$mypwd = ConvertTo-SecureString -String "MySecretPassword123" -Force -AsPlainText

Import-PfxCertificate -FilePath C:\securelocation\connect.example.com.pfx cert:\localMachine\my -Password $mypwd
```

**Important:** In order for the `OrchardCore.OpenId` module to use the certificate's keys for signing, it requires `Read` access to the certificate in the store. This can be granted in various ways, for example:

- `MMC.exe`
    1. Add Snap-In 'Certificates' for Computer Account
    2. Right-Click relevant certificate and select All Tasks, Manage Private Keys
    3. Add the relevant identity (e.g. IIS AppPool\PoolName)
        - Add
        - Advanced
        - Locations: Choose iis server machine name
        - Find Now
        - Search results: Choose your iisServerMachineName\IIS_IUSRS (just one example)
        - OK
    4. Check Allow Read under Permissions
- `WinHttpCertCfg.exe` (grants Full Control)
    1. For example: `winhttpcertcfg -g -c LOCAL_MACHINE\My -s connect.example.com -a AppPoolIdentityName` <https://msdn.microsoft.com/en-us/library/windows/desktop/aa384088(v=vs.85).aspx>

### Use the certificate in Azure

To use the certificate on an Azure hosted site.

1. Upload the certificate to the 'TLS/SSL settings' page of the site Azure portal page.
2. Add a new entry to the Azure site setting page with the following:
    - Key: WEBSITE_LOAD_CERTIFICATES
    - Value: [Thumbprint of the certificate]
3. Select the certificate under `CurrentUser` > `My` certificate store.

## Token validation

- Validates tokens issued by the Orchard OpenID server
  - Configure the validation feature to transparently use the server configuration of another tenant, which has the authorization server feature enabled.
- Validates token by a remote server supporting JWT and OpenID Connect discovery.

Token Validation require the following configuration.

| Property                    | Description                                                                                                      |
|-----------------------------|------------------------------------------------------------------------------------------------------------------|
| Authorization server tenant | The tenant that runs OpenID Connect Server. If none is selected, then the following properties must be provided. |
| Authority                   | The address of the remote OpenID Connect server that issued the token.                                           |
| Audience                    | Defines the intended recipient of the token that must be checked.                                                |

A sample of Token Validation Settings recipe step:

```json
    {
      "name": "OpenIdValidationSettings",
      "Audience": "my_recipient",
      "Authority": "https://idp.domain.com"
    }
```

The step also reads the values from a nested `OpenIdValidationSettings` object, which is the format of the plans exported with the **OpenID validation settings** deployment step:

```json
    {
      "name": "OpenIdValidationSettings",
      "OpenIdValidationSettings": {
        "Audience": "my_recipient",
        "Authority": "https://idp.domain.com"
      }
    }
```

## OIDC client

Authenticates users from an external OpenID Connect identity provider.
If the site allows new users to register, a local user and the external login are linked.
If an "email" claim is received, and a local user is found, then the external login is linked to that account, after authenticating.

### OpenID configuration

Configuration can be set through the _OpenID Connect_ settings menu in the admin dashboard and also through a recipe step.

Available settings are:

- Display name: Display name of the IdP. It is shown in the login form.
- Authority: Authority to use when making OpenIdConnect calls.
- ClientId: The `client_id` part of the query.
- CallbackPath: The request path within the application's base path where the user agent will be returned after sign out from the identity provider. See `post_logout_redirect_uri` from <http://openid.net/specs/openid-connect-session-1_0.html#RedirectionAfterLogout>
- SignedOut CallbackPath: the callback endpoint for signout. Defaults to `/signout-callback-oidc`.
- SignedOut redirect uri: The URI where the user agent will be redirected to after application is signed out from the identity provider. The redirect will happen after the `SignedOutCallbackPath` is invoked.
- Scopes: Extra scopes except openid and profile.
- Response mode: Configure Response Mode see: <http://openid.net/specs/openid-connect-core-1_0.html#ImplicitAuthResponse>. If fragment or query only Code Authentication Flow is allowed.
- Supported flows: Select one of the OIDC flows:
  - Code Authentication Flow (see: <http://openid.net/specs/openid-connect-core-1_0.html#CodeFlowAuth>)
  - Hybrid Authentication Flow (see: <http://openid.net/specs/openid-connect-core-1_0.html#HybridAuthRequest>)
    - Use `code id_token` response type (example: <http://openid.net/specs/openid-connect-core-1_0.html#code-id_token-tokenExample>)
    - Use `code id_token token` response type (example: <http://openid.net/specs/openid-connect-core-1_0.html#code-id_token-tokenExample>)
    - Use `code token` response type (example: <http://openid.net/specs/openid-connect-core-1_0.html#code-tokenExample>)
  - Implicit Authentication Flow (see: <http://openid.net/specs/openid-connect-core-1_0.html#ImplicitAuthRequest>)
    - Use `id_token` response type (example: <http://openid.net/specs/openid-connect-core-1_0.html#id_tokenExample>)
    - Use `id_token token` response type (example: <http://openid.net/specs/openid-connect-core-1_0.html#id_token-tokenExample>)
- Client secret: It is used with one of the 'confidential' flows, code or hybrid.
- Pushed authorization: Whether a pushed authorization request (PAR, see <https://datatracker.ietf.org/doc/html/rfc9126>) is sent before the user is redirected to the identity provider. `UseIfAvailable` (the default) uses PAR when the provider advertises a PAR endpoint, `Disable` never uses it, and `Require` fails the sign-in when the provider doesn't support it. Disable it when the provider's PAR endpoint doesn't work.

A sample of OpenID Connect Client Settings recipe step:

```json
{
      "name": "OpenIdClientSettings",
      "Authority": "http://localhost:44300/t1",
      "DisplayName": "Orchard (t1) IdP",
      "ClientId": "orchard_t2", 
      "CallbackPath": "/signin-oidc",
      "SignedOutCallbackPath": "/signout-callback-oidc",
      "Scopes": "email phone",
      "ResponseMode": "form_post",
      "ResponseType": "code id_token",
      "ClientSecret": "secret",
      "PushedAuthorizationBehavior": "UseIfAvailable"
}
```

## Settings recipe step

All OpenID Connect settings can be configured using the generic `Settings` recipe step:

### Server settings

```json
{
  "steps": [
    {
      "name": "settings",
      "OpenIdServerSettings": {
        "TestingModeEnabled": false,
        "TokenFormat": "JsonWebToken",
        "Authority": "https://www.example.com",
        "AuthorizationEndpointPath": "/connect/authorize",
        "LogoutEndpointPath": "/connect/logout",
        "TokenEndpointPath": "/connect/token",
        "UserinfoEndpointPath": "/connect/userinfo",
        "IntrospectionEndpointPath": "/connect/introspect",
        "RevocationEndpointPath": "/connect/revoke",
        "EnableTokenEndpoint": true,
        "EnableAuthorizationEndpoint": true,
        "EnableLogoutEndpoint": true,
        "EnableUserInfoEndpoint": true,
        "EnableIntrospectionEndpoint": false,
        "EnableRevocationEndpoint": false,
        "AllowPasswordFlow": false,
        "AllowClientCredentialsFlow": false,
        "AllowAuthorizationCodeFlow": true,
        "AllowRefreshTokenFlow": true,
        "AllowImplicitFlow": false,
        "AllowHybridFlow": false,
        "RequireProofKeyForCodeExchange": true,
        "RequireEndSessionConfirmation": true,
        "UseRollingRefreshTokens": false,
        "UseReferenceAccessTokens": false
      }
    }
  ]
}
```

| Property                         | Type    | Description                                                                               |
|----------------------------------|---------|-------------------------------------------------------------------------------------------|
| `TestingModeEnabled`             | Boolean | Whether testing mode is enabled (uses ephemeral signing/encryption keys).                 |
| `TokenFormat`                    | String  | The access token format. Values: `DataProtection`, `JsonWebToken`.                        |
| `Authority`                      | String  | The authority URL used by Orchard to act as an identity server.                           |
| `AuthorizationEndpointPath`      | String  | Path for the authorization endpoint.                                                      |
| `LogoutEndpointPath`             | String  | Path for the logout endpoint.                                                             |
| `TokenEndpointPath`              | String  | Path for the token endpoint.                                                              |
| `UserinfoEndpointPath`           | String  | Path for the userinfo endpoint.                                                           |
| `IntrospectionEndpointPath`      | String  | Path for the introspection endpoint.                                                      |
| `RevocationEndpointPath`         | String  | Path for the revocation endpoint.                                                         |
| `EnableTokenEndpoint`            | Boolean | Whether the token endpoint is enabled.                                                    |
| `EnableAuthorizationEndpoint`    | Boolean | Whether the authorization endpoint is enabled.                                            |
| `EnableLogoutEndpoint`           | Boolean | Whether the logout endpoint is enabled.                                                   |
| `EnableUserInfoEndpoint`         | Boolean | Whether the userinfo endpoint is enabled.                                                 |
| `EnableIntrospectionEndpoint`    | Boolean | Whether the introspection endpoint is enabled.                                            |
| `EnableRevocationEndpoint`       | Boolean | Whether the revocation endpoint is enabled.                                               |
| `AllowPasswordFlow`              | Boolean | Whether the Resource Owner Password flow is allowed.                                      |
| `AllowClientCredentialsFlow`     | Boolean | Whether the Client Credentials flow is allowed.                                           |
| `AllowAuthorizationCodeFlow`     | Boolean | Whether the Authorization Code flow is allowed.                                           |
| `AllowRefreshTokenFlow`          | Boolean | Whether the Refresh Token flow is allowed.                                                |
| `AllowImplicitFlow`              | Boolean | Whether the Implicit flow is allowed.                                                     |
| `AllowHybridFlow`                | Boolean | Whether the Hybrid flow is allowed.                                                       |
| `RequireProofKeyForCodeExchange` | Boolean | Whether PKCE is required for all clients.                                                 |
| `RequireEndSessionConfirmation`  | Boolean | Whether users must confirm logout, even with a valid `id_token_hint`. Defaults to `true`. |
| `UseRollingRefreshTokens`        | Boolean | Whether to use rolling refresh tokens.                                                    |
| `UseReferenceAccessTokens`       | Boolean | Whether to use reference access tokens.                                                   |

### Client settings

```json
{
  "steps": [
    {
      "name": "settings",
      "OpenIdClientSettings": {
        "DisplayName": "External Identity Provider",
        "Authority": "https://idp.example.com",
        "ClientId": "your-client-id",
        "ClientSecret": "your-client-secret",
        "CallbackPath": "/signin-oidc",
        "SignedOutCallbackPath": "/signout-callback-oidc",
        "ResponseType": "code",
        "ResponseMode": "form_post",
        "Scopes": "openid profile email"
      }
    }
  ]
}
```

| Property                | Type   | Description                                                                                                                      |
|-------------------------|--------|----------------------------------------------------------------------------------------------------------------------------------|
| `DisplayName`           | String | The display name for the external identity provider.                                                                             |
| `Authority`             | String | The authority URL of the OpenID Connect provider. **Required.**                                                                  |
| `ClientId`              | String | The client identifier. **Required.**                                                                                             |
| `ClientSecret`          | String | The client secret.                                                                                                               |
| `CallbackPath`          | String | The callback path where the user-agent will be returned.                                                                         |
| `SignedOutCallbackPath` | String | The callback path after sign-out.                                                                                                |
| `SignedOutRedirectUri`  | String | The URI to redirect to after sign-out.                                                                                           |
| `ResponseType`          | String | The OAuth 2.0 response type. Values: `code`, `id_token`, `id_token token`, `code id_token`, `code token`, `code id_token token`. |
| `ResponseMode`          | String | The response mode. Values: `form_post`, `fragment`, `query`.                                                                     |
| `Scopes`                | String | Space-separated list of scopes to request.                                                                                       |

### Validation settings

```json
{
  "steps": [
    {
      "name": "settings",
      "OpenIdValidationSettings": {
        "Audience": "your-resource-server",
        "Authority": "https://idp.example.com",
        "DisableTokenTypeValidation": false,
        "Tenant": "",
        "MetadataAddress": ""
      }
    }
  ]
}
```

| Property                     | Type    | Description                                                           |
|------------------------------|---------|-----------------------------------------------------------------------|
| `Audience`                   | String  | The audience used for token validation.                               |
| `Authority`                  | String  | The authority URL for OpenID Connect discovery.                       |
| `DisableTokenTypeValidation` | Boolean | Whether to disable access token type validation.                      |
| `Tenant`                     | String  | The Orchard tenant for local server validation.                       |
| `MetadataAddress`            | String  | Override the metadata discovery address (for non-standard providers). |

## Videos

This video makes Orchard Core an OpenID Connect identity provider.

<!-- video:openid-overview -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/2LfHIp_oek4" title="OpenID Connect: Orchard Core as an Identity Provider" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video sets the flows, the endpoints and the keys of the OpenID Connect server.

<!-- video:openid-server-settings -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/j2K9WDfZBNs" title="OpenID Connect Server: Flows, Endpoints and Keys" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video adds OpenID Connect applications and scopes.

<!-- video:openid-applications-scopes -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/Pk4EjS09Atg" title="OpenID Connect Applications and Scopes" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video signs in with another identity provider through the OpenID Connect client.

<!-- video:openid-client -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/K1jIAxzrB3U" title="OpenID Connect Client: Sign In With Another Identity Provider" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video protects your APIs by validating OpenID Connect tokens.

<!-- video:openid-token-validation -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/7FoqN91h4fE" title="OpenID Connect Token Validation: Protect Your APIs" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video keeps the signing and encryption keys of OpenID Connect as secrets.

<!-- video:openid-secrets -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/-jL4PsIxIfk" title="OpenID Connect Signing and Encryption Keys as Secrets" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video calls the Orchard Core API with the client credentials flow.

<!-- video:openid-client-credentials-api -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/zNSX-FCHeh4" title="Call the Orchard Core API With Client Credentials" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video serves content to any front end with a headless site.

<!-- video:headless-front-end -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/Kv9_JD4QIj8" title="Headless: Serve Content to Any Front End" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
