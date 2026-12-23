# Email (`OrchardCore.Email`)

This module provides the infrastructure necessary to send emails using multiple email providers.


## Settings

Enabling the `Email` feature will add a new settings page under **Settings → Communication → Email**. You can utilize these settings to set up the default Email provider. The following are the providers that are readily accessible in OrchardCore:


| Provider                                         | Description                                                                                                                                                                                                                                                                                                                                                                                                                                                      |
|--------------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| **Simple mail transfer protocol (SMTP)**         | The SMTP provider utilizes the SMTP protocol for sending email messages. This provider is a component of the `OrchardCore.Email.Smtp` feature. To activate it, edit the `SMTP` tab in the email settings. For detailed information on configuring the SMTP provider, refer to the [SMTP provider documentation](../Email.Smtp/README.md).                                                                                                                        |
| **Simple mail transfer protocol (default SMTP)** | The Default SMTP provider utilization of the SMTP protocol for sending email messages. This provider is a component of the `OrchardCore.Email.Smtp` feature. To activate it, utilize the configuration provider, such as the `appsettings.json` file or environment variables. For detailed information on configuring the SMTP provider, refer to the [SMTP provider documentation](../Email.Smtp/README.md).                                                   |
| **Azure Communication Service**                  | The Azure Communication Service provider utilizes the Azure Communication Services for sending email messages. This provider is a component of the `OrchardCore.Email.Azure` feature. To activate it, edit the `Azure` tab in the email settings. For detailed information on configuring the Azure Communication provider, refer to the [Azure provider documentation](../Email.Azure/README.md).                                                               |
| **Default Azure Communication Service**          | The Default Azure Communication Service provider utilizes the Azure Communication Services for sending email messages. This provider is a component of the `OrchardCore.Email.Azure` feature. To activate it, utilize the configuration provider, such as the `appsettings.json` file or environment variables. For detailed information on configuring the Azure Communication provider, refer to the [Azure provider documentation](../Email.Azure/README.md). |


## Adding Custom Providers

The `OrchardCore.Email` module provides you with the capability to integrate additional providers for dispatching email messages. To achieve this, you can easily create an implementation of the `IEmailProvider` interface, which also implements `IEmailProviderDescriptor` to declare the static `DisplayName` of the provider, and then proceed to register it using one of the following approaches:

If your provider does not require any settings, you may register it using the `AddEmailProvider<>` extension. For instance:

```csharp
services.AddEmailProvider<YourCustomImplementation>("A technical name for your implementation")
```

The display name is a `LocalizationSource` declared as a static member of the provider, so the providers can be listed in the admin without creating them:

```csharp
public class YourCustomImplementation : IEmailProvider, IEmailProviderDescriptor
{
    public static LocalizationSource DisplayName { get; } = LocalizationSource.Create<YourCustomImplementation>("Your custom provider");

    // ...
}
```

However, if you have a complex provider like the included SMTP one, you may implement `IConfigureOptions<EmailProviderOptions>` and register it using the `AddEmailProviderOptionsConfiguration<>` extension. For instance:

```csharp
services.AddEmailProviderOptionsConfiguration<YourCustomImplementation>()
```

Here is and example of how we register the SMTP complex provider:

```csharp
public class SmtpProviderOptionsConfigurations : IConfigureOptions<EmailProviderOptions>
{
    private readonly SmtpOptions _smtpOptions;

    public SmtpProviderOptionsConfigurations(IOptions<SmtpOptions> smtpOptions)
    {
        _smtpOptions = smtpOptions.Value;
    }

    public void Configure(EmailProviderOptions options)
    {
        var typeOptions = EmailProviderTypeOptions.Create<SmtpEmailProvider>();
        typeOptions.IsEnabled = _smtpOptions.IsEnabled;

        options.TryAddProvider(SmtpEmailProvider.TechnicalName, typeOptions);
    }
}
```

If your provider options are built from site settings or other tenant data that can change at runtime, consume them through `IOptionsMonitor<TOptions>` in the provider and any `IConfigureOptions<EmailProviderOptions>` implementation that depends on them. Register `AddSignalOptionsChangeTokenSource<TOptions>()` for any options type that should participate in post-commit refresh, then request invalidation for the affected options types with `IOptionsUpdateNotifier` when the settings editor saves changes.

For example, Orchard Core now refreshes the Azure email provider in-place by invalidating `AzureEmailOptions`, `EmailProviderOptions`, and `EmailOptions`, and the built-in email modules register signal-backed change token sources for those options types so the standard `IOptionsMonitor<TOptions>` can rebuild them from committed tenant state.

## Sending Email Messages

An Email message can be sent by injecting `IEmailService` and invoking the `SendAsync` method. For instance:

```csharp
public class TestController
{
    private readonly IEmailService _emailService;

    public TestController(IEmailService emailService)
    {
        _emailService = emailService;
    }

    public async Task SendSmsMessage()
    {
        var message = new MailMessage
        {
            To = "to-email@test.com",
            Subject = "Subject for the email",
            Body = "Body of the email",
        };

        var result = await _emailService.SendAsync(message);

        if (result.Succeeded) 
        {
            // message was sent!

            return Ok(result);
        }

        return BadRequest(result);
    }
}
```

## Testing Provider

After configuring a provider, you may test it by visiting **Tools → Testing → Email test**.

## Events

You can easily monitor various events triggered during the message-sending process by either implementing the `IEmailServiceEvents` or inheriting from `EmailServiceEventsBase` base class, then registering your service.

## Videos

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/FmgZHpFHCcg" title="YouTube video player" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video sends an email when content is published.

<!-- video:workflows-send-email-on-publish -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/1VGSI2vwPqg" title="Workflows: Send an Email When Content Is Published" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video sets up an SMTP provider and sends a test email.

<!-- video:email-smtp -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/OquGRm3GiMA" title="Email: Configure SMTP and Send a Test Email" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video sends email, SMS and notifications from your own module.

<!-- video:email-sms-in-code -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/WFYZg9GzPcE" title="Send Email, SMS and Notifications From Your Module" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

## Recipe Configuration

Email settings can be configured using the `Settings` recipe step:

```json
{
  "steps": [
    {
      "name": "settings",
      "EmailSettings": {
        "DefaultProviderName": "SMTP"
      }
    }
  ]
}
```

| Property              | Type   | Description                             |
|-----------------------|--------|-----------------------------------------|
| `DefaultProviderName` | String | The name of the default email provider. |

## Remote email administration

See the [Email API](../../api/email/README.md) for the complete contract.

Remote Management exposes the typed `email` settings section and `email test`
when the Email feature is enabled. Both require `AccessRemoteManagement` and
`ManageEmailSettings`; existing admin pages use the same provider selection and
email delivery services.

```sh
pomi settings sections show email
pomi settings sections update email --body '{"defaultProvider":"SMTP"}'
pomi email test --body-file email-test.json
```

Read `availableProviders` to discover enabled provider names. `defaultProvider`
is the stored selection: omission retains it and null restores runtime fallback.
Provider credentials are configured through the owning provider, such as the
[`smtp` section](../Email.Smtp/README.md#remote-smtp-administration).

Example `email-test.json`:

```json
{
  "provider": "SMTP",
  "to": "recipient@example.com",
  "subject": "Delivery test",
  "body": "Test message from Orchard Core."
}
```

Omit `provider` to use the runtime default. Tests accept a single recipient, a
subject up to 256 characters and a plain-text body up to 16384 characters. A
successful request returns HTTP 204, meaning the provider accepted the message;
it does not prove arrival in the recipient's inbox. Invalid input or an invalid or disabled
provider returns 400; a delivery failure returns 502 without connection details or secrets.
Sending is not idempotent: retrying may send another message. Local pickup delivery
can verify message generation without external mail delivery.
