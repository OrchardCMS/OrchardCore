---
features:
  OrchardCore.Sms: SMS
  OrchardCore.Notifications.Sms: SMS Notifications
---

# SMS

This module provides SMS settings configuration.

## SMS Settings

Enabling the `SMS` feature will add a new settings page under **Settings → Communication → SMS**. You can utilize these settings to set up the default SMS provider configuration. The following are the providers that are readily accessible.

| Provider | Description                                                                                                                                                                  |
|----------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `Log`    | This particular provider is exclusively meant for debugging purposes and should never be used in a production environment. It permits the message to be written to the logs. |
| `Twilio` | Opting for this provider enables the utilization of Twilio service for sending SMS messages. Edit the SMS settings to enable this provider.                                  |

:::note

After enabling the SMS feature, you must configure the default provider in order to send SMS messages.

:::

## Configuring the Twilio Providers

To enable the [Twilio](https://www.twilio.com) provider, navigate to **Settings → Communication → SMS**. Click on the `Twilio` tab, click the Enable checkbox and provider your Twilio account info. Then in the `Providers` tab, select Twilio as your default provider.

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

Here is and example of how we register Twilio complex provider:

```csharp
public class TwilioProviderOptionsConfigurations : IConfigureOptions<SmsProviderOptions>
{
    private readonly ISiteService _siteService;

    public TwilioProviderOptionsConfigurations(ISiteService siteService)
    {
        _siteService = siteService;
    }

    public void Configure(SmsProviderOptions options)
    {
        var typeOptions = new SmsProviderTypeOptions(typeof(TwilioSmsProvider));

        var site = _siteService.GetSiteSettingsAsync().GetAwaiter().GetResult();
        var settings = site.GetOrCreate<TwilioSettings>();

        typeOptions.IsEnabled = settings.IsEnabled;

        options.TryAddProvider(TwilioSmsProvider.TechnicalName, typeOptions);
    }
}
```

## Recipe Configuration

SMS settings can be configured using the `Settings` recipe step:

```json
{
  "steps": [
    {
      "name": "settings",
      "SmsSettings": {
        "DefaultProviderName": "Twilio"
      },
      "TwilioSettings": {
        "IsEnabled": true,
        "PhoneNumber": "+1234567890",
        "AccountSID": "your-account-sid",
        "AuthToken": "your-auth-token"
      }
    }
  ]
}
```

### SmsSettings

| Property              | Type   | Description                           |
|-----------------------|--------|---------------------------------------|
| `DefaultProviderName` | String | The name of the default SMS provider. |

### TwilioSettings

| Property      | Type    | Description                                                      |
|---------------|---------|------------------------------------------------------------------|
| `IsEnabled`   | Boolean | Whether the Twilio SMS provider is enabled.                      |
| `PhoneNumber` | String  | The Twilio phone number to send SMS messages from. **Required.** |
| `AccountSID`  | String  | The Twilio Account SID. **Required.**                            |
| `AuthToken`   | String  | The Twilio Auth Token. **Required.**                             |

## Sending SMS Message

An SMS message can be send by injecting `ISmsService` and invoke the `SendAsync` method. For instance

```csharp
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

## SMS Notification {#sms-notification-orchardcorenotificationssms}

**Feature ID:** `OrchardCore.Notifications.Sms`

This feature provides you a way to send user notifications using SMS based on user preferences. [Click here](../Notifications/README.md) to read more about notifications.

## Health Checks

This module provides a health check to report the status for the Twilio SMS service. Refer also to the [Health Checks Section](../HealthChecks/README.md).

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
