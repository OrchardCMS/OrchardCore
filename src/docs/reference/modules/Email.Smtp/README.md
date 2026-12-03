# SMTP (`OrchardCore.Email.Smtp`)

This module provides email providers sending emails through the Simple Mail Transfer Protocol (SMTP).

## SMTP integrations

The module is the **SMTP** integration provider (`OrchardCore.Email.Smtp`), of the `Email` type. Add an SMTP server from **Tools → Integrations**, see [Email](../../../user-manual/settings/email.md), or define it in the configuration or with a recipe, see [Integrations](../Integrations/README.md). SMTP is the provider that can have several integrations (`AllowMultipleInstances = true`): its **Configure** button opens the **SMTP Instances** page, where **Add Instance** adds a server. Each integration registers an email provider, keyed by its identifier and named after it, that the default email provider or an email can select.

The editor of the SMTP integrations is registered by the hidden `OrchardCore.Email.Smtp.UI` feature, enabled with the `Email` and `Integrations` features, while the `OrchardCore.Email.Smtp` feature, which sends the email, is enabled when the first SMTP integration is saved. See [Provider features](../Integrations/README.md#provider-features).

The settings of an integration are stored as `SmtpSettings`:

| Setting                   | Description                                                                                                                         |
|---------------------------|-------------------------------------------------------------------------------------------------------------------------------------|
| `DefaultSender`           | The email of the sender. **Required.**                                                                                              |
| `DeliveryMethod`          | The method for sending the email, `Network` (online) or `SpecifiedPickupDirectory` (offline). |
| `PickupDirectoryLocation` | The tenant-relative directory location for the mailbox (`SpecifiedPickupDirectory`). Use `/` for the base folder itself or `/Subfolder` for folders beneath it. |
| `Host`                    | The SMTP server. **Required** for `Network`.                                                                                         |
| `Port`                    | The SMTP port number.                                                                                                               |
| `AutoSelectEncryption`    | Whether the SMTP select the encryption automatically.                                                                               |
| `RequireCredentials`      | Whether the SMTP requires the user credentials.                                                                                     |
| `UseDefaultCredentials`   | Whether the SMTP will use the default credentials.                                                                                  |
| `EncryptionMethod`        | The SMTP encryption method `None`, `SslTls` or `StartTls`.            |
| `UserName`                | The username for the sender.                                                                                                        |
| `Password`                | The password for the sender, protected with Data Protection (written in clear text in the configuration).                           |
| `PasswordSecretName`      | The name of a secret holding the password, used instead of `Password`.                                                              |
| `ProxyHost`               | The proxy server.                                                                                                                   |
| `ProxyPort`               | The proxy port number.                                                                                                              |
| `IgnoreInvalidSslCertificate` | Whether to ignore invalid SSL certificates.                                                                                     |

The `PickupDirectoryLocationBase` sandboxing `PickupDirectoryLocation` is configuration-only, see below, and applies to every SMTP integration of the tenant.

!!! note
    You must configure `ProxyHost` and `ProxyPort` if the SMTP server runs through a proxy server.

## Default Simple Mail Transfer Protocol (SMTP) Configuration

Besides the SMTP integrations, you may configure the Default SMTP provider by the configuration provider using the following settings. It is registered as the `DefaultSMTP` email provider once the SMTP provider is enabled, for instance by adding an SMTP integration or with the `Feature` recipe step. To define several SMTP servers in the configuration, define SMTP integrations instead, see [Integrations](../Integrations/README.md#configuration).

```json
{
  "OrchardCore": {
    "Email": {
      "Smtp": {
        "DefaultSender": "site@example.com",
        "DeliveryMethod": "Network",
        "PickupDirectoryLocation": "",
        "Host": "localhost",
        "Port": 25,
        // Uncomment if SMTP server runs through a proxy server
        //"ProxyHost": "proxy.domain.com",
        //"ProxyPort": 5050,
        "EncryptionMethod": "SslTls",
        "AutoSelectEncryption": false,
        "UseDefaultCredentials": false,
        "RequireCredentials": true,
        "Username": "",
        "Password": ""
      }
    }
  }
}
```

or

```json
{
  "OrchardCore": {
    "Email": {
      "Smtp": {
        "DefaultSender": "site@example.com",
        "DeliveryMethod": "SpecifiedPickupDirectory",
        "PickupDirectoryLocation": "/"
      }
    }
  }
}
```

To move the pickup directory outside the default tenant folder, set `PickupDirectoryLocationBase` in `appsettings.json` or by environment variable (`OrchardCore__Email__Smtp__PickupDirectoryLocationBase`):

```json
{
  "OrchardCore": {
    "Email": {
      "Smtp": {
        "DefaultSender": "site@example.com",
        "DeliveryMethod": "SpecifiedPickupDirectory",
        "PickupDirectoryLocationBase": "{{ AppData }}\\Drops\\{{ ShellSettings.Name }}",
        "PickupDirectoryLocation": "/Outbound"
      }
    }
  }
}
```

For more information about configurations, please refer to [Configuration](../../modules/Configuration/README.md).

!!! note
    Configuration of the Default SMTP provider is not possible through Admin Settings. Utilize the configuration provider for the necessary setup. The provider will appear only if the configuration exists.

!!! tip
    By default, `PickupDirectoryLocationBase` resolves from `{{ AppData }}\Sites\{{ ShellSettings.Name }}\Emails`. `{{ AppData }}` expands to the configured application data folder and `{{ ShellSettings.Name }}` expands to the current tenant name.

!!! warning
    `PickupDirectoryLocation` is now restricted to `/` or subpaths under `PickupDirectoryLocationBase`. Invalid path characters, absolute paths, and navigation segments are not supported. If you previously used `PickupDirectoryLocation: "C:\\Emails"`, move that value to `PickupDirectoryLocationBase` and use `PickupDirectoryLocation: "/"` or a subfolder such as `"/Outbound"`.


## Recipe Configuration

SMTP integrations are created with the `Integrations` recipe step, see [Integrations](../Integrations/README.md#recipes). The `Properties` hold the `SmtpSettings` described above:

```json
{
  "steps": [
    {
      "name": "Integrations",
      "Integrations": [
        {
          "Id": "company-smtp",
          "Name": "Company SMTP",
          "ProviderName": "OrchardCore.Email.Smtp",
          "IsEnabled": true,
          "Properties": {
            "SmtpSettings": {
              "DefaultSender": "noreply@example.com",
              "Host": "smtp.example.com",
              "Port": 587,
              "AutoSelectEncryption": true,
              "RequireCredentials": true,
              "UserName": "smtp-user",
              "PasswordSecretName": "Smtp.Company-SMTP.Password",
              "DeliveryMethod": "Network"
            }
          }
        }
      ]
    }
  ]
}
```

!!! note
    The SMTP settings used to be kept in the site settings, as `SmtpSettings` set by the `Settings` recipe step. When a site is upgraded, they are moved to an SMTP integration named **SMTP**, which replaces the `SMTP` default provider, see [Migrating from settings to integrations](../Integrations/README.md#migrating-from-settings-to-integrations).

## Credits

### MailKit

<https://github.com/jstedfast/MailKit>

Copyright 2013-2019 Xamarin Inc
Licensed under the MIT License

## Video

This video sets up an SMTP provider and sends a test email.

<!-- video:email-smtp -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/OquGRm3GiMA" title="Email: Configure SMTP and Send a Test Email" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
