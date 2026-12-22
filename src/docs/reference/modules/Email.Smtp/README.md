# Email (`OrchardCore.Email.Smtp`)

This module provides an Email provider for sending emails through the Simple Mail Transfer Protocol (SMTP).

## Simple Mail Transfer Protocol (SMTP) Settings

To enable the `SMTP` provider, navigate to **Settings → Communication → Email**. Click on the `SMTP` tab, click the Enable checkbox, and provide your SMTP configuration. Then in the `Providers` tab, select SMTP as your default provider.

Here are the available SMTP settings

| Setting                   | Description                                                                                                                         |
|---------------------------|-------------------------------------------------------------------------------------------------------------------------------------|
| `DefaultSender`           | The email of the sender.                                                                                                            |
| `DeliveryMethod`          | The method for sending the email, `SmtpDeliveryMethod.Network` (online) or `SmtpDeliveryMethod.SpecifiedPickupDirectory` (offline). |
| `PickupDirectoryLocation` | The tenant-relative directory location for the mailbox (`SmtpDeliveryMethod.SpecifiedPickupDirectory`). Use `/` for the base folder itself or `/Subfolder` for folders beneath it. |
| `PickupDirectoryLocationBase` | The base directory used to sandbox `PickupDirectoryLocation`. This setting is configuration-only, supports Fluid templates, and defaults to `{{ AppData }}\Sites\{{ ShellSettings.Name }}\Emails`. |
| `Host`                    | The SMTP server.                                                                                                                    |
| `Port`                    | The SMTP port number.                                                                                                               |
| `AutoSelectEncryption`    | Whether the SMTP select the encryption automatically.                                                                               |
| `RequireCredentials`      | Whether the SMTP requires the user credentials.                                                                                     |
| `UseDefaultCredentials`   | Whether the SMTP will use the default credentials.                                                                                  |
| `EncryptionMethod`        | The SMTP encryption method `SmtpEncryptionMethod.None`, `SmtpEncryptionMethod.SSLTLS` or `SmtpEncryptionMethodSTARTTLS`.            |
| `UserName`                | The username for the sender.                                                                                                        |
| `Password`                | The password for the sender.                                                                                                        |
| `ProxyHost`               | The proxy server.                                                                                                                   |
| `ProxyPort`               | The proxy port number.                                                                                                              |

!!! note
    You must configure `ProxyHost` and `ProxyPort` if the SMTP server runs through a proxy server.

## Default Simple Mail Transfer Protocol (SMTP) Configuration

You may configure the Default SMTP provider by the configuration provider using the following settings:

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

SMTP email settings can be configured using the `Settings` recipe step:

```json
{
  "steps": [
    {
      "name": "settings",
      "SmtpSettings": {
        "IsEnabled": true,
        "DefaultSender": "noreply@example.com",
        "Host": "smtp.example.com",
        "Port": 587,
        "AutoSelectEncryption": true,
        "RequireCredentials": true,
        "UseDefaultCredentials": false,
        "EncryptionMethod": "StartTls",
        "UserName": "smtp-user",
        "Password": "smtp-password",
        "DeliveryMethod": "Network"
      }
    }
  ]
}
```

| Property                      | Type    | Description                                                                                     |
|-------------------------------|---------|-------------------------------------------------------------------------------------------------|
| `IsEnabled`                   | Boolean | Whether the SMTP email provider is enabled.                                                     |
| `DefaultSender`               | String  | The default sender email address.                                                               |
| `Host`                        | String  | The SMTP server hostname. **Required.**                                                         |
| `Port`                        | Integer | The SMTP server port. Default: `25`.                                                            |
| `AutoSelectEncryption`        | Boolean | Whether to automatically select the encryption method.                                          |
| `RequireCredentials`          | Boolean | Whether the SMTP server requires authentication.                                                |
| `UseDefaultCredentials`       | Boolean | Whether to use the default system credentials.                                                  |
| `EncryptionMethod`            | String  | The encryption method. Values: `None`, `SslTls`, `StartTls`.                                    |
| `UserName`                    | String  | The username for SMTP authentication.                                                           |
| `Password`                    | String  | The password for SMTP authentication.                                                           |
| `ProxyHost`                   | String  | The proxy server hostname.                                                                      |
| `ProxyPort`                   | Integer | The proxy server port.                                                                          |
| `IgnoreInvalidSslCertificate` | Boolean | Whether to ignore invalid SSL certificates.                                                     |
| `DeliveryMethod`              | String  | The delivery method. Values: `Network`, `SpecifiedPickupDirectory`.                             |
| `PickupDirectoryLocation`     | String  | The relative directory path for storing emails when using the pickup directory delivery method. |

## Credits

### MailKit

<https://github.com/jstedfast/MailKit>

Copyright 2013-2019 Xamarin Inc
Licensed under the MIT License

## Video

This video sets up an SMTP provider and sends a test email.

<!-- video:email-smtp -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/OquGRm3GiMA" title="Email: Configure SMTP and Send a Test Email" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

## Remote SMTP administration

With Remote Management enabled, `settings sections` exposes the `smtp` section
when `OrchardCore.Email.Smtp` is enabled. The caller needs `AccessRemoteManagement`
and `ManageEmailSettings`. SMTP updates require HTTPS.

```sh
pomi settings sections schema smtp
pomi settings sections show smtp
pomi settings sections update smtp --body-file smtp.json
```

Example `smtp.json` for a tenant-local pickup directory:

```json
{
  "isEnabled": true,
  "defaultSender": "admin@example.com",
  "deliveryMethod": "SpecifiedPickupDirectory",
  "pickupDirectoryLocation": "/"
}
```

For network delivery use `deliveryMethod: "Network"`, `host`, `port`, and the
schema's encryption and authentication fields. These are tenant settings; the
host-configured Default SMTP provider and pickup base directory remain separate.
Pickup paths stay within that tenant's configured base directory.

Omitted properties retain their values. Enable the provider in the same update
when configuring a disabled provider. Disabling retains its configuration and
clears its default-provider selection. Enabling selects SMTP automatically only
when no default provider is selected. Use the `email` section to select among
available providers explicitly.

`password` is write-only: neither plaintext nor protected ciphertext is returned.
Readback supplies `hasPassword`. Omit the password to retain it, provide a nonempty
value to replace it, or use `clearPassword: true` to remove it. Do not set and clear
it together. Invalid updates preserve the stored configuration. Unchanged updates,
including the same password, do not request an options refresh. Keep credential
files private and avoid placing secrets in command arguments or shell history.

Use [`pomi email test`](../Email/README.md#remote-email-administration) to verify
delivery after the settings update completes.
