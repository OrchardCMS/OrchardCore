# SMS (`OrchardCore.Sms`)

This module sends SMS messages through the SMS integrations of the site, and provides the **Twilio** integration provider.

## SMS Settings

Enabling the `SMS` feature enables the [Integrations](../Integrations/README.md) feature and exposes the `Sms` integration type, so that SMS services are configured from **Tools → Integrations**. The SMS feature has no settings page: the default SMS provider, used when a message doesn't select one, is chosen on **Tools → Integrations** with **Set as Default**, and kept in `SmsSettings.DefaultProviderName`. The providers are:

| Provider | Description |
|----------|-------------|
| An SMS integration | Each enabled SMS integration, such as a Twilio account, is a provider keyed by the identifier of the integration and named after it. |
| `Log`    | This particular provider is exclusively meant for debugging purposes and should never be used in a production environment. It permits the message to be written to the logs. It is only available in the `Development` environment. |

!!! note
    The first SMS integration that is enabled becomes the default provider. Choose another one with **Set as Default** on **Tools → Integrations**. The **Settings → Communication → SMS** page was removed in 4.0; the **Tools → Testing → SMS Test** page is kept.

## Twilio integrations (`OrchardCore.Sms.Twilio`)

The **Twilio** integration provider sends SMS messages through a [Twilio](https://www.twilio.com) account. It has a single integration, configured from **Tools → Integrations**, see [SMS](../../../user-manual/settings/sms.md), or define it in the configuration or with a recipe, see [Integrations](../Integrations/README.md). The settings of an integration are stored as `TwilioSettings`:

| Property | Type | Description |
| --- | --- | --- |
| `PhoneNumber` | String | The Twilio phone number to send SMS messages from. **Required.** |
| `AccountSID` | String | The Twilio Account SID. **Required.** |
| `AuthToken` | String | The Twilio Auth Token, protected with Data Protection (written in clear text in the configuration). |
| `AuthTokenSecretName` | String | The name of a secret holding the auth token, used instead of `AuthToken`. |

!!! note
    The editor of the Twilio integration is registered by the hidden `OrchardCore.Sms.Twilio.UI` feature, enabled with the `SMS` and `Integrations` features, while the `OrchardCore.Sms.Twilio` feature, which sends the messages, is enabled when the Twilio integration is saved. See [Provider features](../Integrations/README.md#provider-features).

!!! note
    Twilio used to be part of the `SMS` feature, configured in the site settings. When a site is upgraded, the SMS feature enables the Twilio provider when Twilio settings exist, and the settings are moved to a Twilio integration named **Twilio**, see [Migrating from settings to integrations](../Integrations/README.md#migrating-from-settings-to-integrations).

## Additional Available Providers

- [Azure Communication](../Sms.Azure/README.md) service provider.

## Adding Custom Providers

The `OrchardCore.Sms` module provides you with the capability to integrate additional providers for dispatching SMS messages. To achieve this, you can easily create an implementation of the `ISmsProvider` interface and then proceed to register it using one of the following approaches:

If your provider does not require any settings like the `LogProvider`, you may register it like this.

```csharp
services.AddSmsProvider<YourCustomImplementation>("A technical name for your implementation")
```

However, if you have a complex provider like the Twilio provider, you may implement `IConfigureOptions<SmsProviderOptions>` and register it using the following extensions

```csharp
services.AddSmsProviderOptionsConfiguration<YourCustomImplementation>()
```

A provider that connects to an external service is best offered as an [integration provider](../Integrations/README.md#declaring-a-provider) of the `Sms` type. It then registers one SMS provider per integration, keyed by the identifier of the integration, with its name as `DisplayName` and a `Factory` creating the provider for that integration. Here is how the Twilio provider registers its integrations:

```csharp
public sealed class TwilioProviderOptionsConfigurations : IConfigureOptions<SmsProviderOptions>
{
    private readonly IIntegrationStore _integrationStore;

    public TwilioProviderOptionsConfigurations(IIntegrationStore integrationStore)
    {
        _integrationStore = integrationStore;
    }

    public void Configure(SmsProviderOptions options)
    {
        foreach (var integration in _integrationStore.GetAllAsync().GetAwaiter().GetResult())
        {
            if (integration.ProviderName != TwilioConstants.ProviderName)
            {
                continue;
            }

            options.TryAddProvider(integration.Id, new SmsProviderTypeOptions(typeof(TwilioSmsProvider))
            {
                IsEnabled = integration.IsEnabled,
                DisplayName = integration.Name,
                Factory = serviceProvider => ActivatorUtilities.CreateInstance<TwilioSmsProvider>(serviceProvider, integration),
            });
        }
    }
}
```

The SMS feature refreshes `SmsProviderOptions` when an SMS integration is created, updated or deleted, without reloading the tenant.

## Recipe Configuration

The Twilio integration is created with the `Integrations` recipe step, and the default provider can be set with the `Settings` recipe step:

```json
{
  "steps": [
    {
      "name": "Integrations",
      "Integrations": [
        {
          "Id": "support-line",
          "Name": "Support line",
          "ProviderName": "OrchardCore.Sms.Twilio",
          "Properties": {
            "TwilioSettings": {
              "PhoneNumber": "+1234567890",
              "AccountSID": "your-account-sid",
              "AuthTokenSecretName": "Twilio.Support-line.AuthToken"
            }
          }
        }
      ]
    },
    {
      "name": "settings",
      "SmsSettings": {
        "DefaultProviderName": "support-line"
      }
    }
  ]
}
```

### SmsSettings

| Property              | Type   | Description                           |
|-----------------------|--------|---------------------------------------|
| `DefaultProviderName` | String | The name of the default SMS provider: the identifier of an SMS integration, or the name of a provider set in the configuration. |

## Sending SMS Message

An SMS message can be send by injecting `ISmsService` and invoke the `SendAsync` method. For instance

```c#
public class TestController
{
    private readonly ISmsService _smsService;

    public TestController(ISmsService smsService)
    {
        _smsService = smsService;
    }

    public async Task SendSmsMessage()
    {
        var message = new SmsMessage
        {
            To = "+17023451234",
            Message = "It's easy to send an SMS message using Orchard!",
        };

        var result = await _smsService.SendAsync(message);

        if (result.Succeeded) 
        {
            // message was sent!

            return Ok(result);
        }

        return BadRequest(result);
    }
}
```

## Workflows

When both the `SMS` and `Workflows` features are enabled at the same time, a new "Send SMS" workflow task will become available to allow you to send SMS message using workflow.

## SMS Notification (`OrchardCore.Notifications.Sms`)

This feature provides you a way to send user notifications using SMS based on user preferences. [Click here](../Notifications/README.md) to read more about notifications.

## Health Checks

The **Twilio** provider adds a health check reporting whether the enabled Twilio integrations can connect to the Twilio service. Refer also to the [Health Checks Section](../HealthChecks/README.md).

## Credits

### Google's libphonenumber library

<https://github.com/twcclegg/libphonenumber-csharp>

## Videos

This video sets up an SMS provider and sends a test message.

<!-- video:sms-settings -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/f_C50Hp40A8" title="SMS: Configure a Provider and Send a Test Message" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video keeps users informed in the admin, by email and by SMS.

<!-- video:notifications -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/NQt6iotuW8Y" title="Notifications: Keep Users Informed in the Admin, by Email and SMS" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video sends email, SMS and notifications from your own module.

<!-- video:email-sms-in-code -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/WFYZg9GzPcE" title="Send Email, SMS and Notifications From Your Module" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
