# Email (`OrchardCore.Email`)

This module provides the infrastructure necessary to send emails using multiple email providers.


## Settings

Enabling the `Email` feature enables the [Integrations](../Integrations/README.md) feature and exposes the `Email` integration type, so that email services are configured from **Tools → Integrations**. The email feature has no settings page: the default email provider, used when an email doesn't select one, is chosen on **Tools → Integrations** with **Set as Default**, and kept in `EmailSettings.DefaultProviderName`. The providers are:

| Provider | Description |
|----------|-------------|
| An email integration | Each enabled email integration, such as an SMTP server or an Azure Communication Services resource, is a provider keyed by the identifier of the integration and named after it. See the [SMTP provider](../Email.Smtp/README.md) and the [Azure provider](../Email.Azure/README.md). |
| **Simple Mail Transfer Protocol (Default SMTP)** | The `DefaultSMTP` provider, set in the configuration, such as the `appsettings.json` file or environment variables, once the SMTP provider is enabled. See the [SMTP provider documentation](../Email.Smtp/README.md). |
| **Default Azure Communication Service** | The `DefaultAzure` provider, set in the configuration once the Azure provider is enabled. See the [Azure provider documentation](../Email.Azure/README.md). |

The first email integration that is enabled becomes the default provider. When no default is selected, or the selected one is disabled, an enabled provider is used, such as a provider set in the configuration.

!!! note
    The **Settings → Communication → Email** page was removed in 4.0: the default email integration is chosen on **Tools → Integrations**, which uses the `IDefaultIntegrationStore` of the Email feature. The **Tools → Testing → Email Test** page is kept.

## Adding Custom Providers

The `OrchardCore.Email` module provides you with the capability to integrate additional providers for dispatching email messages. To achieve this, you can easily create an implementation of the `IEmailProvider` interface and then proceed to register it using one of the following approaches:

If your provider does not require any settings, you may register it using the `AddEmailProvider<>` extension. For instance:

```csharp
services.AddEmailProvider<YourCustomImplementation>("A technical name for your implementation")
```

However, if you have a complex provider like the included SMTP one, you may implement `IConfigureOptions<EmailProviderOptions>` and register it using the `AddEmailProviderOptionsConfiguration<>` extension. For instance:

```csharp
services.AddEmailProviderOptionsConfiguration<YourCustomImplementation>()
```

A provider that connects to an external service is best offered as an [integration provider](../Integrations/README.md#declaring-a-provider) of the `Email` type, so that administrators add its configurations from **Tools → Integrations**. It then registers one email provider per integration, keyed by the identifier of the integration, with a `Factory` creating the provider for that integration. Here is how the SMTP provider registers its integrations:

```csharp
public sealed class SmtpProviderOptionsConfigurations : IConfigureOptions<EmailProviderOptions>
{
    private readonly IIntegrationStore _integrationStore;

    public SmtpProviderOptionsConfigurations(IIntegrationStore integrationStore)
    {
        _integrationStore = integrationStore;
    }

    public void Configure(EmailProviderOptions options)
    {
        foreach (var integration in _integrationStore.GetAllAsync().GetAwaiter().GetResult())
        {
            if (integration.ProviderName != SmtpIntegrationConstants.ProviderName)
            {
                continue;
            }

            options.TryAddProvider(integration.Id, new EmailProviderTypeOptions(typeof(SmtpEmailProvider))
            {
                IsEnabled = integration.IsEnabled,
                Factory = serviceProvider => ActivatorUtilities.CreateInstance<SmtpEmailProvider>(serviceProvider, integration),
            });
        }
    }
}
```

The Email feature refreshes `EmailProviderOptions` and `EmailOptions` when an email integration is created, updated or deleted, without reloading the tenant.

If your provider options are built from site settings or other tenant data that can change at runtime, consume them through `IOptionsMonitor<TOptions>` in the provider and any `IConfigureOptions<EmailProviderOptions>` implementation that depends on them. Register `AddSignalOptionsChangeTokenSource<TOptions>()` for any options type that should participate in post-commit refresh, then request invalidation for the affected options types with `IOptionsUpdateNotifier` when the settings editor saves changes.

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

After configuring a provider, you may test it by visiting **Tools → Testing → Email Test**.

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

The email integrations are created with the `Integrations` recipe step, see [Integrations](../Integrations/README.md#recipes). The default email provider can be set with the `Settings` recipe step:

```json
{
  "steps": [
    {
      "name": "settings",
      "EmailSettings": {
        "DefaultProviderName": "company-smtp"
      }
    }
  ]
}
```

| Property              | Type   | Description                             |
|-----------------------|--------|-----------------------------------------|
| `DefaultProviderName` | String | The name of the default email provider: the identifier of an email integration, or the name of a provider set in the configuration, such as `DefaultSMTP`. |
