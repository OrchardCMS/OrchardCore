---
last_update:
  date: 2026-05-23
page_authors:
  - "Hisham Bin Ateya"
  - "Mike Alhayek"
  - "James Pretorius"
  - "Zoltán Lehóczky"
features:
  OrchardCore.Email.Azure: Azure Communication Services Email
---

# Azure Communication Services Email

This module adds Email providers for sending emails through [Azure Communication Services](https://learn.microsoft.com/en-us/azure/communication-services/concepts/email/email-overview).

## **Azure Communication Services** Provider Configuration

Enabling this module will introduce a new tab labeled **Azure Communication Services** within the email settings, allowing you to configure the service. To access these settings, navigate to `Settings` → `Communication` → `Email` and click on the **Azure Communication Services** tab. The following are the available settings

| Setting            | Description                                                                                                           |
|--------------------|-----------------------------------------------------------------------------------------------------------------------|
| `DefaultSender`    | The email of the sender. This will override the `DefaultSender` setting in [`OrchardCore.Email`](../Email/README.md). |
| `ConnectionString` | The ACS connection string that will be used to deliver the email.                                                     |

## **Default Azure Communication Services** Provider Configuration

You may configure the Default Azure Email Service provider by the configuration provider using the following settings:

```json
{
  "OrchardCore_Email_AzureCommunicationServices": {
    "DefaultSender": "",
    "ConnectionString": ""
  }
}
```

For more information about configurations, please refer to [Configuration](../Configuration/README.md).

:::note

Configuration of the **Default Azure Communication Services** provider is not possible through Admin Settings. Utilize the configuration provider for the necessary setup. The provider will appear only if the configuration exists.

:::

## Recipe Configuration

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
