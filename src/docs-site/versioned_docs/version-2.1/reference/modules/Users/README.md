---
last_update:
  date: 2024-09-18
page_authors:
  - "Mike Alhayek"
  - "Zoltán Lehóczky"
  - "Gábor Domonkos"
  - "Gábor Pór"
  - "Jasmin Savard"
  - "Hisham Bin Ateya"
  - "Niraj Soni"
  - "Tokyo1985"
  - "Michael Petrinolis"
  - "awyl"
features:
  OrchardCore.Users: Users
  OrchardCore.Users.ExternalAuthentication: External Authentication
  OrchardCore.Users.ChangeEmail: Users Change Email
  OrchardCore.Users.Registration: Users Registration
  OrchardCore.Users.ResetPassword: Users Reset Password
  OrchardCore.Users.TimeZone: User Time Zone
  OrchardCore.Users.Localization: User Localization
  OrchardCore.Users.CustomUserSettings: Custom User Settings
  OrchardCore.Users.AuditTrail: Users Audit Trail
  OrchardCore.Users.Authentication.CacheTicketStore: Users Authentication Ticket Store
  OrchardCore.Users.2FA: Two-Factor Authentication Services
  OrchardCore.Users.2FA.AuthenticatorApp: Two-Factor Authenticator App Method
  OrchardCore.Users.2FA.Email: Two-Factor Email Method
  OrchardCore.Users.2FA.Sms: Two-Factor SMS Method
---

# Users

The Users module enables authentication UI and user management.

## Features

The module contains the following features apart from the base feature:

- Users Change Email: Allows users to change their email address.
- Users Registration: Allows new users to sign up to the site and ask to confirm their email.
- External User Authentication: Enables a way to authenticate users using an external identity provider.
- Reset Password: Allows users to reset their password.
- User Time Zone: Provides a way to set the time zone per user.
- Custom User Settings: See [its own documentation page](CustomUserSettings/README.md).
- [Users authentication ticket store](./TicketStore.md): Stores users authentication tickets on server in memory cache instead of cookies. If distributed cache feature is enabled it will store authentication tickets on distributed cache.
- Two-Factor Authentication Services: Provides Two-factor core services. This feature cannot be manually enabled or disable as it is enabled by dependency on demand.
- Two-Factor Email Method: Allows users to two-factor authenticate using an email.
- Two-Factor Authenticator App Method: Allows users to two-factor authenticate using any Authenticator App.
- User Localization: Allows ability to configure user culture per user from admin UI.

## Two-factor authentication

Starting with version 1.7, OrchardCore is shipped with everything you need to secure your app with two-factor authentication. To use two-factor authentication, simply enable "Two-Factor Email Method" and/or "Two-Factor Authenticator App Method" features. You can configure the process based on your need by navigating to `Security` >> `Settings` >> `User Login`. Click on the "Two-Factor Authentication" tab and update the settings as needed.

## User localization

The feature adds the ability to configure the culture per user from the admin UI.

This feature adds a `RequestCultureProvider` to retrieve the current user culture from its claims. This feature will set a new user claim with a `CultureClaimType` named "culture". It also has a culture option to fall back to other ASP.NET Request Culture Providers by simply setting the user culture to "Use site's culture" which will also be the selected default value.

## Custom paths

If you want to specify custom paths to access the authentication related urls, you can change them by using this option in the appsettings.json:

```json
  "OrchardCore": {
    "OrchardCore_Users": {
      "LoginPath": "Login",
      "LogoffPath": "Users/LogOff",
      "ChangePasswordUrl": "ChangePassword",
      "ChangePasswordConfirmationUrl": "ChangePasswordConfirmation",
      "ExternalLoginsUrl": "ExternalLogins",
      "ExternalLoginsUrl": "ExternalLogins",
      "TwoFactorAuthenticationPath": "TwoFactor"
    }
  }
```

## Videos

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/78m04Inmilw" title="Dynamic user permissions - Orchard Core Demo" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/ZgDkWUi2HGs" title="Assign Role Dynamic Permissions - Orchard Core Demo" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/83-6Kj-IXPw" title="Two-factor Authentication - Orchard Core Demo" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/BbJG_wdHbak" title="Enhance the two-factor authentication process and make the UI extensible - Orchard Core Demo" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/FmgZHpFHCcg" title="User management in Orchard Core - Dojo Course 3 (06)" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/b-lHY0NxZNI" title="Event handlers in Orchard Core - Dojo Course 3 (34)" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share" allowfullscreen></iframe>
