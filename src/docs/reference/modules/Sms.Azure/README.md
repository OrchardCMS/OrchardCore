# Azure Communication Services SMS (`OrchardCore.Sms.Azure`)

This feature provides SMS providers for sending SMS through [Azure Communication Services SMS](https://learn.microsoft.com/en-us/azure/communication-services/concepts/sms/concepts).

## Azure Communication Services integrations

The feature is the **Azure Communication Services SMS** integration provider (`OrchardCore.Sms.Azure`), of the `Sms` type. It has a single integration, configured from **Tools → Integrations**, see [SMS](../../../user-manual/settings/sms.md), or define it in the configuration or with a recipe, see [Integrations](../Integrations/README.md). The integration registers an SMS provider, keyed by its identifier and named after it. Its editor is registered by the hidden `OrchardCore.Sms.Azure.UI` feature, and the provider feature is enabled when the integration is saved, see [Provider features](../Integrations/README.md#provider-features). The `DefaultAzure` provider is set in the configuration, see below.

The settings of an integration are stored as `AzureSmsSettings`:

| Property | Type | Description |
| --- | --- | --- |
| `PhoneNumber` | String | The phone number to send SMS messages from. **Required.** |
| `ConnectionString` | String | The Azure Communication Services connection string, protected with Data Protection (written in clear text in the configuration). |
| `ConnectionStringSecretName` | String | The name of a secret holding the connection string, used instead of `ConnectionString`. |

## Recipe Configuration

Azure Communication Services integrations are created with the `Integrations` recipe step, see [Integrations](../Integrations/README.md#recipes):

```json
{
  "steps": [
    {
      "name": "Integrations",
      "Integrations": [
        {
          "Name": "Azure SMS",
          "ProviderName": "OrchardCore.Sms.Azure",
          "Properties": {
            "AzureSmsSettings": {
              "PhoneNumber": "+1234567890",
              "ConnectionStringSecretName": "AzureSms.ConnectionString"
            }
          }
        }
      ]
    }
  ]
}
```

!!! note
    The Azure settings used to be kept in the site settings, as `AzureSmsSettings` set by the `Settings` recipe step. When a site is upgraded, they are moved to an integration named **Azure Communication Services SMS**, see [Migrating from settings to integrations](../Integrations/README.md#migrating-from-settings-to-integrations).

## **Default Azure Communication Services** Provider Configuration

You may configure the **Default Azure Communication Services** using any configuration provider via the following settings:

```json
{
  "OrchardCore": {
    "Sms": {
      "Azure": {
        "PhoneNumber": "",
        "ConnectionString": ""
      }
    }
  }
}
```

For more information about configurations, please refer to [Configuration](../Configuration/README.md).

!!! note
    Configuration of the **Default Azure Communication Services** provider cannot be performed through Admin Settings. Instead, use the configuration provider for setup. Note that the provider will only appear if the configuration is present.

## Video

This video sets up an SMS provider and sends a test message.

<!-- video:sms-settings -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/f_C50Hp40A8" title="SMS: Configure a Provider and Send a Test Message" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
