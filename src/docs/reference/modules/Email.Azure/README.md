---
features:
  OrchardCore.Email.Azure: Azure Communication Services Email
---

# Azure Communication Services email

This module adds Email providers for sending emails through [Azure Communication Services](https://learn.microsoft.com/en-us/azure/communication-services/concepts/email/email-overview).

## **Azure Communication Services** provider configuration

Enabling this module will introduce a new tab labeled **Azure Communication Services** within the email settings, allowing you to configure the service. To access these settings, navigate to **Settings → Communication → Email** and click on the **Azure Communication Services** tab. The following are the available settings

| Setting            | Description                                                                                                           |
|--------------------|-----------------------------------------------------------------------------------------------------------------------|
| `DefaultSender`    | The email of the sender. This will override the `DefaultSender` setting in [`OrchardCore.Email`](../Email/README.md). |
| `ConnectionString` | The ACS connection string that will be used to deliver the email.                                                     |

## **Default Azure Communication Services** provider configuration

You may configure the Default Azure Email Service provider by the configuration provider using the following settings:

```json
{
  "OrchardCore": {
    "Email": {
      "Azure": {
        "DefaultSender": "",
        "ConnectionString": ""
      }
    }
  }
}
```

For more information about configurations, please refer to [Configuration](../Configuration/README.md).

:::note

Configuration of the **Default Azure Communication Services** provider is not possible through Admin Settings. Utilize the configuration provider for the necessary setup. The provider will appear only if the configuration exists.

:::

## Runtime updates

`AzureEmailOptions` is populated from tenant site settings, so custom services that need to observe admin changes without reloading the tenant should inject `IOptionsMonitor<AzureEmailOptions>` instead of `IOptions<AzureEmailOptions>`. The module registers a signal-backed `IOptionsChangeTokenSource<AzureEmailOptions>`, and when the Azure email settings are updated Orchard Core invalidates the relevant option monitors after the YesSql session commits successfully, allowing running nodes to rebuild the provider options from the committed settings.

## Recipe configuration

Azure email settings can be configured using the `Settings` recipe step:

```json
{
  "steps": [
    {
      "name": "settings",
      "AzureEmailSettings": {
        "IsEnabled": true,
        "DefaultSender": "noreply@example.com",
        "ConnectionString": "endpoint=https://your-resource.communication.azure.com/;accesskey=..."
      }
    }
  ]
}
```

| Property           | Type    | Description                                                       |
|--------------------|---------|-------------------------------------------------------------------|
| `IsEnabled`        | Boolean | Whether the Azure email provider is enabled.                      |
| `DefaultSender`    | String  | The default sender email address.                                 |
| `ConnectionString` | String  | The Azure Communication Services connection string. **Required.** |

## Video

This video sends email through Azure Communication Services.

<!-- video:email-azure-communication-services -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/FOt1wX2NPRI" title="Azure Communication Services Email" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
