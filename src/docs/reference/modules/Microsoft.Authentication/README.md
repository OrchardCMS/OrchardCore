---
features:
  OrchardCore.Microsoft.Authentication.MicrosoftAccount: Microsoft Account Authentication
  OrchardCore.Microsoft.Authentication.AzureAD: Microsoft Entra ID (Azure Active Directory) Authentication
---

# Microsoft authentication

This module configures Orchard to support Microsoft Account and/or Microsoft Entra ID (Azure Active Directory) accounts.

## Microsoft Account

Authenticates users with their Microsoft Account.
If the site allows to register new users, a local user is created and the Microsoft Account is linked.
If a local user with the same email is found, then the external login is linked to that account, after authenticating.

:::note

If you want to allow users to authenticate with their Microsoft account, but also with work or school accounts, use multi-tenant Entra ID authentication described below instead.

:::

You should create an app in the [Application Registration Portal](https://apps.dev.microsoft.com) and add the web platform.

Give a name for your App, create a secret that you will use it as AppSecret in Orchard, and allow the implicit flow. The default callback at Orchard is [tenant]/signin-microsoft or can be set as needed.

Configuration can be set through the **Microsoft authentication → Microsoft Account** settings menu in the admin dashboard.

Available settings are:

- AppId: Application id in the Application Registration Portal.
- AppSecret: The application secret that will be used by Orchard.
- CallbackPath: The request path within the application's base path where the user-agent will be returned. The middleware will process this request when it arrives.
If no value is provided, setup Microsoft Account app to use the default path /signin-microsoft.

## Microsoft Entra ID (Azure Active Directory)

Authenticates users with their Microsoft Entra ID Account, including Microsoft work, school, and personal accounts (such as Skype, Xbox, Outlook.com). If the site allows to register new users, a local user is created and the Microsoft Entra ID account is linked. If a local user with the same email is found, then the external login is linked to that account, after authenticating.

:::note

If you only want to allow Microsoft Accounts, use the Microsoft Account feature described above.

:::

First, you need to create an Microsoft Entra ID app on the [Azure Portal](https://portal.azure.com) for your Microsoft Entra ID tenant.

1. Go to the "Azure Active Directory" menu, which will open your organization's Active Directory settings.
2. Open "App registrations" and click "New registration" to start creating a new app registration.
3. Use the following settings:
    - Name: We suggest the name of your web app, e.g. "My App". This is not the same display name that you need to specify for the login later and it doesn't need to match anything else.
    - Supported account types: The feature supports both single and multitenant Microsoft Entra ID, including personal accounts.
    - Redirect URI: While supposedly optional, you have to specify one for the login flow to work with web apps. Add the URL that will handle Microsoft Entra ID login redirects; by default, this is `/signin-oidc` under your app's root URL, e.g. "<https://example.com/signin-oidc>" (upon login, users will be redirected to the page they visited previously, this isn't for that).
4. Once the app is created, note the following details of it, as displayed in the Azure Portal, which will be necessary to configure in Orchard Core later:
    - Application (client) ID
    - Directory (tenant) ID (not required for multitenant usage)
5. Configure the rest of the authentication settings of the app under its "Authentication" menu. There, under "Implicit grant and hybrid flows", enable both "Access tokens (used for implicit flows)" and "ID tokens (used for implicit and hybrid flows)". Without these, login will fail with errors.
6. Configure the `email` claim under the "Token configuration" menu. Click "Add optional claim", as "Token type" select "ID", then select "email" and click "Add". Without this, Orchard can't match logins based on the user's email, and thus existing users won't be able to log in.

You are now ready to configure Microsoft Entra ID login in Orchard too. After enabling the "Microsoft Entra ID (Azure Active Directory) Authentication" feature, you will see the "Settings" → "Security" → "Authentication" → "Microsoft Entra ID" menu in the admin. We recommend to configure at least the following settings:

- Display name: The text that will be displayed on the Orchard login screen. We recommend something like "My Company Microsoft account".
- AppId: Use the above-mentioned "Application (client) ID" from the Azure Portal.
- TenantId: Use the above-mentioned "Directory (tenant) ID" from the Azure Portal. For multi-tenant applications, use 'common' or 'organizations' as noted below.
- CallbackPath: We recommend not changing this unless you want to handle the login callback from your custom code, or if the `/signin-oidc` path is used by something else. This is the path within the application's base path where the user-agent will be returned after login. The middleware will process this request when it arrives. If no value is provided, the default `/signin-oidc` is used, which requires no further setup. If you change this, you will also need to use it under "Redirect URIs" of the app in the Azure Portal.

Now, the login screen will display a button for Microsoft Entra ID login:

![The login page, with the My Company Microsoft account button to log in with Microsoft Entra ID.](images/entra-id-login-button.webp)

Existing users who have the same e-mail address in Orchard and in Microsoft Entra ID will be able to log in and attach their two accounts. New users will be able to register if registration is otherwise enabled and set up, see below.

### Multi-tenant app registrations

This feature supports either single-tenant or multi-tenant app registrations. Be aware of the audiences allowed to authenticate.

- Single-tenant apps are only available in the tenant they were registered in, also known as their home tenant.
- Multi-tenant apps are available to users in both their home tenant and other tenants.

When you register and configure an application, you can configure it to be single-tenant or multi-tenant by setting the audience and tenant ID as follows:

| Audience                                                                                                     | Single/multi-tenant | Tenant ID                                              | Who can sign in                                                                                                                                                                                                                                                                                   |
|--------------------------------------------------------------------------------------------------------------|---------------------|--------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Accounts in your directory only                                                                              | Single tenant       | Use the "Directory (tenant) ID" from the Azure Portal. | All user and guest accounts in your directory can authenticate. Use this option if your target audience is internal to your organization.                                                                                                                                                         |
| Accounts in any Microsoft Entra directory                                                                    | Multi-tenant        | `organizations`                                        | All users and guests with a work or school account from Microsoft can authenticate. This includes schools and businesses that use Microsoft 365. Use this option if your target audience is business or educational customers.                                                                    |
| Accounts in any Microsoft Entra directory and personal Microsoft accounts (such as Skype, Xbox, Outlook.com) | Multi-tenant        | `common`                                               | All users with a work or school, or personal Microsoft account can authenticate. It includes schools and businesses that use Microsoft 365 as well as personal accounts that are used to sign in to services like Xbox and Skype. Use this option to target the widest set of Microsoft accounts. |

:::warning

When configuring your application for multitenancy, it's crucial to be aware of the security implications. Allowing users from any Microsoft Entra directory and personal Microsoft accounts to authenticate can significantly broaden the potential user base. 

:::

### Recipe step

The Microsoft Entra ID can be set during recipes using the settings step. Here is a sample step:

```json
{
"name": "azureADSettings",
"appId": "your-app-id",
"tenantId": "your-tenant-id",
"displayName": "Orchard Core AD App",
"callbackPath": "/signin-oidc",
"saveTokens": false
}
```

The step also reads the values from a nested `AzureADSettings` object, which is the format of the plans exported with the **Microsoft Entra ID settings** deployment step:

```json
{
  "name": "AzureADSettings",
  "AzureADSettings": {
    "AppId": "your-app-id",
    "TenantId": "your-tenant-id",
    "DisplayName": "Orchard Core AD App",
    "CallbackPath": "/signin-oidc",
    "SaveTokens": false
  }
}
```

In the same way, the `MicrosoftAccountSettings` recipe step reads the `AppId`, `AppSecret`, `AppSecretSecretName`, `CallbackPath` and `SaveTokens` values from the step itself, or from a nested `MicrosoftAccountSettings` object as exported with the **Microsoft Account settings** deployment step.

`AppSecretSecretName` is the name of the secret of the [Secrets](../Secrets/README.md) module that contains the app secret. It takes precedence over `AppSecret`. The plan only contains the name of the secret, so the secret itself must also exist in the site that imports the plan, see the [Secrets deployment step](../Secrets/README.md#deployment-step).

Both steps keep the current value of `SaveTokens` when it's omitted, and the `MicrosoftAccountSettings` step does the same for `AppSecretSecretName`. To stop using a secret of the Secrets module and use `AppSecret` instead, set `AppSecretSecretName` to an empty string.

## User registration

- Enable the `OrchardCore.Users.Registration` feature when you want local site registration in addition to Microsoft Account or Microsoft Entra ID authentication.
- New external-user creation and profile generation are controlled from the Users module's [`ExternalRegistrationSettings`](../Users/README.md#external-authentication-settings).
- Apart from during login, existing users can link their account to their Microsoft Account and/or Microsoft Entra ID login through the External Logins link from User menu.

### Settings recipe step

Both Microsoft Account and Microsoft Entra ID settings can also be configured using the generic `Settings` recipe step:

```json
{
  "steps": [
    {
      "name": "settings",
      "MicrosoftAccountSettings": {
        "AppId": "your-app-id",
        "AppSecret": "your-app-secret",
        "CallbackPath": "/signin-microsoft",
        "SaveTokens": false
      },
      "AzureADSettings": {
        "DisplayName": "Orchard Core AD App",
        "AppId": "your-app-id",
        "TenantId": "your-tenant-id",
        "CallbackPath": "/signin-oidc",
        "SaveTokens": false
      }
    }
  ]
}
```

#### Microsoft Account settings

| Property       | Type    | Description                                                                  |
|----------------|---------|------------------------------------------------------------------------------|
| `AppId`        | String  | The Application ID from the Application Registration Portal. **Required.**   |
| `AppSecret`    | String  | The Application Secret. **Required.**                                        |
| `CallbackPath` | String  | The request path where the user-agent will be returned after authentication. |
| `SaveTokens`   | Boolean | Whether to save the access and refresh tokens.                               |

#### Microsoft Entra ID settings

| Property       | Type    | Description                                                                                |
|----------------|---------|--------------------------------------------------------------------------------------------|
| `DisplayName`  | String  | The display name shown on the login screen.                                                |
| `AppId`        | String  | The Application (client) ID from the Azure Portal. **Required.**                           |
| `TenantId`     | String  | The Directory (tenant) ID. Use `common` or `organizations` for multi-tenant. **Required.** |
| `CallbackPath` | String  | The request path where the user-agent will be returned after authentication.               |
| `SaveTokens`   | Boolean | Whether to save the access and refresh tokens.                                             |

## Microsoft Account & Microsoft Entra ID (Azure Active Directory) settings configuration {#microsoft-account-microsoft-entra-id-azure-active-directory-settings-configuration}

The `OrchardCore.Microsoft.Authentication` module allows the user to use configuration values to override the settings configured from the admin area by calling the `ConfigureMicrosoftAccountSettings()` or `ConfigureAzureADSettings()` extension methods on `OrchardCoreBuilder` when initializing the app.

The following configuration values can be customized:

```json
{
  "OrchardCore": {
    "Authentication": {
      "MicrosoftAccount": {
        "AppId": "",
        "AppSecret": "",
        "CallbackPath": "/signin-microsoft",
        "SaveTokens": false
      }
    }
  }
}
```

```json
{
  "OrchardCore": {
    "Authentication": {
      "AzureAD": {
        "DisplayName": "",
        "AppId": "",
        "TenantId": "",
        "CallbackPath": "/signin-oidc",
        "SaveTokens": false
      }
    }
  }
}
```

For more information please refer to [Configuration](../../modules/Configuration/README.md).

## Videos

This video lets people sign in with their Microsoft Entra ID work accounts.

<!-- video:microsoft-entra-id-login -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/OXEUydnCudc" title="Microsoft Entra ID: Sign In With Work Accounts" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video lets people sign in with their personal Microsoft accounts.

<!-- video:microsoft-account-login -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/0BsXC43cXJ0" title="Microsoft Account: Sign In With Personal Microsoft Accounts" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
