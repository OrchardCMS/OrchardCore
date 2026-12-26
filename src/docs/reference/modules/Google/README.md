---
features:
  OrchardCore.Google.GoogleAuthentication: Google Authentication
  OrchardCore.Google.Analytics: Google Analytics
  OrchardCore.Google.TagManager: Google Tag Manager
---

# Google

This module adds Google features to OrchardCore.

## Google Analytics

Enable Google Analytics Feature to integrate tracking on the front end site.

Navigate to [Google Analytics](https://analytics.google.com/analytics/web) portal and select the Analytics account you want to use.

Copy the Tracking ID from the Admin->Tracking Info->Tracking Code link.

Το configure Orchard Core, go to **Google → Google Analytics** settings menu in the admin dashboard and enter the Tracking ID.

## Google Tag Manager

Enable Google Tag Manager Feature to integrate on the front end site.

Navigate to [Google Tag Manager](https://tagmanager.google.com/) portal and create a Tag Manager account.

Copy the _Container ID_ generated for you to use on your website.

Το configure Orchard Core, go to **Google → Google Tag Manager** settings menu in the admin dashboard and enter the Container ID.

## Google authentication

Enable Google Authentication to allow users to use their Google Account to login.

Create a project in the [Google API Console](https://console.developers.google.com/projectselector/apis/library).

Add the Google+ API to your project. Navigate to Credentials and Create Credentials for your site.

In the 'Which API are you using' question select the Google+ API

In the 'Where will you be calling the API from' question select the Web server (e.g. node.js, Tomcat).

In the 'What data will you be accessing' question select 'User data'

Now click the 'What credentials do I need?' button and set the ClientID.  
You must also set the authorized redirect URI to point to your Orchard instance. The default url in OrchardCore is [tenant]/signin-google

The next step is to parameterize the consent screen that will appear to the user.

Now you can download your credentials.

Configuration can be set through the **Google → Google authentication** settings menu in the admin dashboard.

Available settings are:

+ ClientID: The client_id field value in the downloaded json file.
+ ClientSecret: The client_secret field value in the downloaded json file.
+ CallbackPath: The request path within the application's base path where the user-agent will be returned. The middleware will process this request when it arrives.  
If no value is provided, setup Callback URL in Google API to use the default path /signin-google.

## Users registration

- Enable the `OrchardCore.Users.Registration` feature when you also want local site registration.
- New external-user creation and profile generation are controlled from the Users module's [`ExternalRegistrationSettings`](../Users/README.md#external-authentication-settings).
- An existing user can link the account through the External Logins link from the user menu.

## Google settings configuration

The `OrchardCore.Google` module allows the user to use configuration values to override the settings configured from the admin area by calling the `ConfigureGoogleSettings()` extension method on `OrchardCoreBuilder` when initializing the app.

The following configuration values can be customized:

```json
{
  "OrchardCore": {
    "Authentication": {
      "Google": {
        "ClientID": "",
        "ClientSecret": "",
        "CallbackPath": "/signin-google",
        "SaveTokens": false
      }
    }
  }
}
```

For more information please refer to [Configuration](../Configuration/README.md).

## Recipe configuration

Google module settings can be configured using the `Settings` recipe step:

### Google authentication {#google-authentication_1}

```json
{
  "steps": [
    {
      "name": "settings",
      "GoogleAuthenticationSettings": {
        "ClientID": "your-client-id.apps.googleusercontent.com",
        "ClientSecret": "your-client-secret",
        "CallbackPath": "/signin-google",
        "SaveTokens": false
      }
    }
  ]
}
```

| Property       | Type    | Description                                                                  |
|----------------|---------|------------------------------------------------------------------------------|
| `ClientID`     | String  | The Client ID from the Google Cloud Console. **Required.**                   |
| `ClientSecret` | String  | The Client Secret from the Google Cloud Console. **Required.**               |
| `CallbackPath` | String  | The request path where the user-agent will be returned after authentication. |
| `SaveTokens`   | Boolean | Whether to save the access and refresh tokens.                               |

### Google Analytics {#google-analytics_1}

```json
{
  "steps": [
    {
      "name": "settings",
      "GoogleAnalyticsSettings": {
        "TrackingID": "G-XXXXXXXXXX"
      }
    }
  ]
}
```

| Property     | Type   | Description                                     |
|--------------|--------|-------------------------------------------------|
| `TrackingID` | String | The Google Analytics tracking ID. **Required.** |

### Google Tag Manager {#google-tag-manager_1}

```json
{
  "steps": [
    {
      "name": "settings",
      "GoogleTagManagerSettings": {
        "ContainerID": "GTM-XXXXXXX"
      }
    }
  ]
}
```

| Property      | Type   | Description                                        |
|---------------|--------|----------------------------------------------------|
| `ContainerID` | String | The Google Tag Manager container ID. **Required.** |

## Videos

This video measures your visitors with Google Analytics and Google Tag Manager.

<!-- video:google-analytics-tag-manager -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/Vk-BUPp_Guo" title="Google Analytics and Tag Manager: Measure Your Visitors" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video lets visitors create their own accounts.

<!-- video:users-registration -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/bEGdevqvzPk" title="User Registration: Let Visitors Create Accounts" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video lets users sign in with Google.

<!-- video:google-login -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/lWP48Su6cP4" title="Google Sign-In: Let Users Sign In With Google" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video builds a members area with registration, roles and members-only pages.

<!-- video:build-a-members-area -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/zkYk-F01wQg" title="Build a Members Area: Registration, Roles and Members-Only Pages" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
