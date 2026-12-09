# Azure Communication Services Email (`OrchardCore.Email.Azure`)

This module adds Email providers for sending emails through [Azure Communication Services](https://learn.microsoft.com/en-us/azure/communication-services/concepts/email/email-overview).

## Azure Communication Services integrations

The module is the **Azure Communication Services Email** integration provider (`OrchardCore.Email.Azure`), of the `Email` type. It has a single integration, configured from **Tools → Integrations**, see [Email](../../../user-manual/settings/email.md), or define it in the configuration or with a recipe, see [Integrations](../Integrations/README.md). The integration registers an email provider, keyed by its identifier and named after it. Its editor is registered by the hidden `OrchardCore.Email.Azure.UI` feature, and the provider feature is enabled when the integration is saved, see [Provider features](../Integrations/README.md#provider-features).

The settings of an integration are stored as `AzureEmailSettings`:

| Property | Type | Description |
| --- | --- | --- |
| `DefaultSender` | String | The email of the sender. **Required.** |
| `ConnectionString` | String | The ACS connection string, protected with Data Protection (written in clear text in the configuration). |
| `ConnectionStringSecretName` | String | The name of a secret holding the connection string, used instead of `ConnectionString`. |

## **Default Azure Communication Services** Provider Configuration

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

!!! note
    Configuration of the **Default Azure Communication Services** provider is not possible through Admin Settings. Utilize the configuration provider for the necessary setup. The provider will appear only if the configuration exists.

## Runtime updates

An email provider is registered for each integration, and the providers are refreshed when an integration is created, updated or deleted, without reloading the tenant. The provider reads the settings of its integration each time it sends an email.

## Recipe Configuration

Azure Communication Services integrations are created with the `Integrations` recipe step, see [Integrations](../Integrations/README.md#recipes):

```json
{
  "steps": [
    {
      "name": "Integrations",
      "Integrations": [
        {
          "Name": "Azure email",
          "ProviderName": "OrchardCore.Email.Azure",
          "Properties": {
            "AzureEmailSettings": {
              "DefaultSender": "noreply@example.com",
              "ConnectionStringSecretName": "AzureEmail.ConnectionString"
            }
          }
        }
      ]
    }
  ]
}
```

!!! note
    The Azure settings used to be kept in the site settings, as `AzureEmailSettings` set by the `Settings` recipe step. When a site is upgraded, they are moved to an integration named **Azure Communication Services**, see [Migrating from settings to integrations](../Integrations/README.md#migrating-from-settings-to-integrations).

## Video

This video sends email through Azure Communication Services.

<!-- video:email-azure-communication-services -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/FOt1wX2NPRI" title="Azure Communication Services Email" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
