# Integrations (`OrchardCore.Integrations`)

The Integrations module connects a site to external services, such as an SMTP server sending its email or a Twilio account sending its text messages. Each connection is an **integration**: a named and configured instance of an **integration provider**. Administrators add and configure integrations under **Tools → Integrations**, see [Integrations](../../../user-manual/administration/integrations.md) in the User Manual.

!!! note "Scope"
    This module models configured connections to external services: each integration is a named set of settings for a provider. It doesn't package a solution, such as a name, a logo, a recipe and one settings form that enables features, as described in [issue #20334](https://github.com/OrchardCMS/OrchardCore/issues/20334). Such packages may be added later under another name, and build on these connections.

## Concepts

| Concept | What it is | Where it comes from |
| --- | --- | --- |
| Integration type | A kind of service a feature consumes, such as `Email` or `Sms`, with a display name, a description and an icon. | Registered by the feature that consumes the integrations, e.g. the **Email** feature exposes the `Email` type. |
| Integration provider | The code that talks to one service, such as SMTP, Twilio or Azure Communication Services. It offers integrations of one type or more, e.g. a service sending both email and text messages. | A feature declared with the `IntegrationProvider` manifest attribute. |
| Integration | A named instance of a provider, with its own settings and its own enabled state. A provider can have any number of integrations, e.g. one SMTP server for transactional email and another one for newsletters. | Created from the admin, by the `Integrations` recipe step, or defined in the `OrchardCore:Integrations` configuration section. |

Integrations are data, kept apart from the features:

- A provider is a feature only because its code is in a module that has to be loaded. Provider features aren't listed on the **Tools → Features** page. They are enabled automatically, with the features they depend on, when an integration of the provider is added from the admin, imported by a recipe, or defined in the configuration.
- The settings of an integration are stored in the integration, not in the site settings, and an integration is enabled or disabled on its own, without enabling or disabling any feature and without reloading the tenant.
- The Integrations page lists the providers with a type exposed by an enabled feature: enabling the **Email** feature makes the email providers available. A provider of several types is listed under each type that is exposed, and its integrations are integrations of each of these types, e.g. one account used both as an email and as an SMS provider.

## Integration types

A feature consuming integrations exposes their type with `AddIntegrationType<TLocalizer>()`. The localizer of `TLocalizer` translates the display name and the description:

```csharp
services.AddIntegrationType<EmailIntegrationHandler>(EmailConstants.IntegrationType, (type, S) =>
{
    type.DisplayName = S["Email"];
    type.Description = S["Services that send the email of the site, such as notifications and password resets."];
    type.Icon = "fa-solid fa-envelope";
    type.Position = 10;
});
```

The types are kept in `IntegrationOptions.Types`. The types shipped with Orchard Core are:

| Type | Exposed by | Providers |
| --- | --- | --- |
| `Email` | **Email** (`OrchardCore.Email`) | **SMTP** (`OrchardCore.Email.Smtp`), **Azure Communication Services Email** (`OrchardCore.Email.Azure`) |
| `Sms` | **SMS** (`OrchardCore.Sms`) | **Twilio** (`OrchardCore.Sms.Twilio`), **Azure Communication Services SMS** (`OrchardCore.Sms.Azure`) |

## Declaring a provider

A provider is declared in the manifest of its module with the `IntegrationProvider` attribute, which derives from the `Feature` attribute and takes the same properties, plus the types of its integrations and an icon:

```csharp
[assembly: IntegrationProvider(
    Id = "MyCompany.Email.SendGrid",
    Name = "SendGrid",
    Description = "Sends email through a SendGrid account.",
    IntegrationTypes = [EmailConstants.IntegrationType],
    Icon = "fa-solid fa-paper-plane",
    Category = "Communication",
    Dependencies =
    [
        EmailConstants.FeatureId,
        IntegrationConstants.FeatureId,
    ]
)]
```

- The identifier of the feature is the technical name of the provider, stored in `Integration.ProviderName`.
- `IntegrationTypes` lists every type the provider offers, e.g. `[EmailConstants.IntegrationType, SmsConstants.IntegrationType]` for a service sending both. The provider is offered while at least one of them is exposed, and `IntegrationProvider.Types` holds the exposed ones; `provider.HasType("Email")` tells whether it offers one. Depend on the features exposing all the types only when the provider needs them; otherwise depend on `IntegrationConstants.FeatureId` and let each consuming feature register the services it needs.
- `feature.IsIntegrationProvider()` and `feature.GetIntegrationProvider()` tell whether an `IFeatureInfo` is a provider.
- A provider can live in the same module as other features: Twilio is the `OrchardCore.Sms.Twilio` feature of the SMS module, registered by a startup class with `[Feature(TwilioConstants.ProviderName)]`.

## The configuration screen

An integration is configured with one editor, built by the display drivers of `Integration`. The Integrations module renders the name and the enabled state of every integration, and each provider renders its own settings with a driver deriving from `IntegrationProviderDisplayDriver<TSettings>` (namespace `OrchardCore.Integrations.Drivers`, package `OrchardCore.Integrations.Core`). The base class takes care of what every provider does the same way:

- It only applies to the integrations of its provider, whose name it takes in its constructor.
- It binds the fields under the name of the settings, e.g. `Integration.SendGridSettings.ApiKey`, as every driver of the editor shares the prefix of the integration.
- It loads the settings from the properties of the integration, under the name of `TSettings`, before `EditSettings` and `UpdateSettingsAsync`, and saves them after `UpdateSettingsAsync`.
- It never updates the settings of a read-only integration, one defined in the configuration of the tenant, whose editor is still shown.
- `UpdateCredentialAsync()` applies a credential rendered with the `<secret-input>` tag helper: a new value is protected with the given Data Protection purpose, an empty value keeps the current one, and a secret is referenced by its name when the **Secrets** feature is on.

```csharp
internal sealed class SendGridIntegrationDisplayDriver : IntegrationProviderDisplayDriver<SendGridSettings>
{
    internal readonly IStringLocalizer S;

    public SendGridIntegrationDisplayDriver(
        IServiceProvider serviceProvider,
        IStringLocalizer<SendGridIntegrationDisplayDriver> stringLocalizer)
        : base("MyCompany.Email.SendGrid", serviceProvider)
    {
        S = stringLocalizer;
    }

    protected override IDisplayResult EditSettings(Integration integration, SendGridSettings settings, BuildEditorContext context)
        => Initialize<SendGridSettingsViewModel>("SendGridSettings_Edit", model =>
        {
            model.ApiKey = SecretInputViewModel.Create(settings.ApiKey, settings.ApiKeySecretName);
            model.ApiKeySecretName = IntegrationSecretNames.Suggest("SendGrid", integration.Name, nameof(SendGridSettings.ApiKey));
        }).Location(l => l.Zone("Content", "5").Card(S["SendGrid account"], "10"));

    protected override async Task UpdateSettingsAsync(Integration integration, SendGridSettings settings, UpdateEditorContext context)
    {
        var model = new SendGridSettingsViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        var apiKey = await UpdateCredentialAsync(model.ApiKey, context, nameof(model.ApiKey), "SendGrid", settings.ApiKey, settings.ApiKeySecretName);

        if (apiKey.Succeeded)
        {
            settings.ApiKey = apiKey.ProtectedValue;
            settings.ApiKeySecretName = apiKey.SecretName;
        }
    }
}
```

Override `EditSettingsAsync` instead of `EditSettings` when the editor needs asynchronous work. Validation errors are added to `context.Updater.ModelState`, e.g. `context.Updater.ModelState.AddModelError(Prefix, nameof(model.ApiKey), S["The API key is required."])`. The SMTP, Azure Communication Services and Twilio providers are written this way.

Register it in the startup of the provider feature: `services.AddDisplayDriver<Integration, SendGridIntegrationDisplayDriver>()`.

## Using integrations at runtime

| Service | Lifetime | Use it to |
| --- | --- | --- |
| `IIntegrationStore` | Singleton | Read the integrations from the cache, e.g. from an options configuration. The returned instances are shared and must not be changed. |
| `IIntegrationManager` | Scoped | Create, validate, update and delete integrations, invoking the handlers. `FindByIdAsync()` returns a copy that can be changed. |
| `IIntegrationProviderManager` | Scoped | List the available providers, and enable the feature of a provider. |
| `IIntegrationHandler` | Scoped | React to the life cycle of integrations, registered with `AddIntegrationHandler<THandler>()`. Derive from `IntegrationHandlerBase`. |

A consuming feature usually turns each integration of its type into a service of its own. The email providers, for instance, register one email provider per integration, keyed by the identifier of the integration, which the **Default provider** of the email settings references:

```csharp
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
```

The Email and SMS features refresh their provider options with an `IIntegrationHandler` when one of their integrations is created, updated or deleted, so a change applies without reloading the tenant. The first enabled integration of a type also becomes its default provider.

### The default integration of a type

A type whose integrations have a default one, used when nothing selects an integration, registers an `IDefaultIntegrationStore`. The **Integrations** page then shows a **Default** badge on that integration and a **Set as default** action on the other enabled ones. The Email and SMS features keep it in the default provider of their site settings:

```csharp
services.AddScoped<IDefaultIntegrationStore, EmailDefaultIntegrationStore>();
```

An integration of a provider of several types can be the default one of each type separately: the list shows a badge and a **Set as default for {type}** action per type. `GetDefaultIdAsync()` returns the integration actually used, including a fallback when the site settings select none, and `SetDefaultIdAsync()` changes it. When the default email or SMS integration is disabled or deleted, the last enabled provider of the type is used.

### Provider features

A provider is a feature of its own, depending on the feature exposing its type. Disabling that feature, such as **SMS**, also disables its providers, and their integrations show a **Provider off** state. When the tenant is activated, the providers of the enabled integrations whose type is exposed are enabled again, like the providers of the integrations of the configuration.

## Credentials and secrets

A provider keeps its credentials protected with Data Protection in the settings of its integrations, or references a secret of the [Secrets](../Secrets/README.md) module. Describing a credential with `AddIntegrationCredential<TLocalizer>()` lets the **Tools → Security → Migrate Secrets** page move it to a secret, and lets a credential be written in clear text in the configuration:

```csharp
services.AddIntegrationCredential<SmtpIntegrationDisplayDriver>((credential, S) =>
{
    credential.ProviderName = SmtpIntegrationConstants.ProviderName;
    credential.SettingsName = nameof(SmtpSettings);
    credential.ValueProperty = nameof(SmtpSettings.Password);
    credential.SecretNameProperty = nameof(SmtpSettings.PasswordSecretName);
    credential.ProtectorName = SmtpIntegrationConstants.ProtectorName;
    credential.SecretNamePrefix = SmtpIntegrationConstants.SecretNamePrefix;
    credential.DisplayName = S["Password"];
});
```

The secret suggested for a credential is named after the provider, the integration and the credential, e.g. `Smtp.Company-SMTP.Password`.

| Provider | Settings | Credential | Secret reference |
| --- | --- | --- | --- |
| `OrchardCore.Email.Smtp` | `SmtpSettings` | `Password` | `PasswordSecretName` |
| `OrchardCore.Email.Azure` | `AzureEmailSettings` | `ConnectionString` | `ConnectionStringSecretName` |
| `OrchardCore.Sms.Twilio` | `TwilioSettings` | `AuthToken` | `AuthTokenSecretName` |
| `OrchardCore.Sms.Azure` | `AzureSmsSettings` | `ConnectionString` | `ConnectionStringSecretName` |

## Configuration

Integrations can be defined in the configuration of a tenant, in the `OrchardCore:Integrations` section, one entry per integration keyed by its identifier. They are listed on the Integrations page, can't be changed or deleted from the admin, and their providers are enabled when the tenant starts:

```json
{
  "OrchardCore": {
    "Integrations": {
      "transactional-smtp": {
        "Name": "Transactional email",
        "ProviderName": "OrchardCore.Email.Smtp",
        "IsEnabled": true,
        "Properties": {
          "SmtpSettings": {
            "DefaultSender": "noreply@example.com",
            "Host": "smtp.example.com",
            "Port": 587,
            "RequireCredentials": true,
            "UserName": "smtp-user",
            "Password": "smtp-password"
          }
        }
      },
      "support-sms": {
        "Name": "Support line",
        "ProviderName": "OrchardCore.Sms.Twilio",
        "Properties": {
          "TwilioSettings": {
            "PhoneNumber": "+15555550100",
            "AccountSID": "AC00000000000000000000000000000000",
            "AuthTokenSecretName": "Twilio.SupportLine.AuthToken"
          }
        }
      }
    }
  }
}
```

| Property | Description |
| --- | --- |
| `Name` | The name of the integration, unique within the tenant. Defaults to its identifier. |
| `ProviderName` | Required. The technical name of the provider. |
| `IsEnabled` | Whether the integration is enabled. Defaults to `true`. |
| `Properties` | The settings of the integration, one object per settings type of the provider, with the properties documented by the provider. |

A credential described with `AddIntegrationCredential()` is written in clear text, and protected when it's read, or referenced with the name of a secret. The values `true` and `false` are read as booleans, except for credentials, and the children of a section whose keys are indexes (`0`, `1`, ...) as an array. Credentials are sensitive values: provide them through user secrets, environment variables or a key vault rather than `appsettings.json`, e.g. `OrchardCore__Integrations__transactional-smtp__Properties__SmtpSettings__Password`.

The Email and SMS providers also keep their configuration-only default providers, such as the `OrchardCore:Email:Smtp` section, which register a provider named `DefaultSMTP` once the SMTP provider is enabled.

## Recipes

The `Integrations` recipe step creates or updates integrations, and enables the features of their providers. An integration is matched by its `Id` when one is given, then by its `Name`. An existing integration is only updated when the `ProviderName` of the item, if any, is its provider, and when the result is valid, e.g. its name isn't the name of another integration; otherwise the step reports an error:

```json
{
  "steps": [
    {
      "name": "feature",
      "enable": [ "OrchardCore.Email" ]
    },
    {
      "name": "Integrations",
      "Integrations": [
        {
          "Id": "transactional-smtp",
          "Name": "Transactional email",
          "ProviderName": "OrchardCore.Email.Smtp",
          "IsEnabled": true,
          "Properties": {
            "SmtpSettings": {
              "DefaultSender": "noreply@example.com",
              "Host": "smtp.example.com",
              "Port": 587,
              "RequireCredentials": true,
              "UserName": "smtp-user",
              "PasswordSecretName": "Smtp.Transactional.Password"
            }
          }
        }
      ]
    }
  ]
}
```

A credential described with `AddIntegrationCredential()` is written in clear text, and protected by the step, protected with the Data Protection keys of the tenant, as a deployment plan exports it, or referenced with the name of a secret, as the `PasswordSecretName` above. Prefer secrets: a recipe holding a password in clear text exposes it to whoever reads the recipe.

The step needs the **Integrations** feature: enable a feature consuming integrations, such as **Email**, in an earlier step.

## Deployment

The **All Integrations** deployment step exports the integrations created from the admin and by recipes, with their settings, as an `Integrations` recipe step. The integrations of the configuration aren't exported. Credentials are exported as they are stored: protected with the keys of the source tenant, or as references to secrets, so that integrations moved to another environment are best configured with secrets.

## Permissions

| Permission | Description |
| --- | --- |
| `ManageIntegrations` | *Manage integrations*: add, configure, enable, disable and delete integrations. Granted to the Administrator role. |

## Migrating from settings to integrations

The SMTP, Azure Communication Services Email, Twilio and Azure Communication Services SMS providers used to be configured in the site settings, under **Settings → Communication → Email** and **Settings → Communication → SMS**. When a site is upgraded:

1. The **Email** and **SMS** features enable the **Integrations** feature, which they depend on.
2. The SMS feature enables the **Twilio** provider (`OrchardCore.Sms.Twilio`), which used to be part of it, when Twilio settings exist.
3. Each provider creates an integration from its settings when they hold a configuration, named after the provider (**SMTP**, **Azure Communication Services**, **Twilio** or **Azure Communication Services SMS**), enabled when the provider was enabled. Credentials keep their protected values and their secret references.
4. When the default email or SMS provider was the migrated provider (`SMTP`, `Azure` or `Twilio`), the new integration becomes the default provider.

The site settings are left in place, so nothing is lost, but they are no longer read. Each migration runs once per tenant, and does nothing when the provider already has integrations. A provider whose settings were never configured gets no integration.

Data migrations of other providers can do the same with `CreateIntegrationFromSiteSettingsAsync<TSettings>()` and `EnsureIntegrationsFeatureEnabledAsync()`, see `SmtpIntegrationMigrations`.

## Which features are integrations

A feature is an integration provider when it connects the site to one external service among others of the same kind, through settings an administrator enters, and when several configurations of it can make sense. The features of Orchard Core were reviewed with these rules:

| Feature | Decision | Reason |
| --- | --- | --- |
| SMTP (`OrchardCore.Email.Smtp`) | Integration | An email service configured by administrators; several servers can be used. |
| Azure Communication Services Email (`OrchardCore.Email.Azure`) | Integration | Same as SMTP. |
| Twilio (`OrchardCore.Sms.Twilio`) | Integration | An SMS service; it was part of the SMS feature and became a provider of its own. |
| Azure Communication Services SMS (`OrchardCore.Sms.Azure`) | Integration | Same as Twilio. |
| Google, Microsoft Account, Microsoft Entra ID, Meta Login, GitHub and X sign-in, OpenID Connect Client | Candidates for an `Authentication` type | External identity providers configured by administrators. Each integration would be an authentication scheme, so they need the authentication options to be rebuilt when an integration changes; this is planned as a follow-up. |
| Google Analytics, Google Tag Manager, Meta Pixel | Candidates for an `Analytics` type | Tracking scripts configured by administrators. |
| ReCaptcha (`OrchardCore.ReCaptcha`) | Candidate for a `Captcha` type | A bot protection service, with other services (hCaptcha, Turnstile) to come. |
| X (Twitter) Integration (`OrchardCore.Twitter`) | Candidate | An API client used by workflow activities. |
| Elasticsearch, Azure AI Search | Candidates for a `Search` type | External search services, configured in the configuration today. Index profiles would reference an integration, which is a larger change. |
| Lucene, Indexing, Search | Feature | Local functionality, without an external service. |
| Azure Media Storage, Amazon Media Storage, their image caches | Feature | Hosting choices made by the host, read when the tenant starts. |
| Redis, SignalR backplanes, Azure Blob data protection, Azure shells configuration | Feature | Infrastructure of the host. |
| Secrets - Azure Key Vault | Feature | Already a secret store of the Secrets module, which has its own stores. |
| ClamAV Antivirus Scanner | Feature | Infrastructure of the host. |
| Data Pipelines - FTP and SFTP | Feature, for now | The connection is part of each pipeline step; they could use a `File transfer` type later. |
| OpenID Connect Server, Management and Token Validation | Feature | The site acts as the service. |
| Meta Social Plugins Widgets | Feature | Content widgets, without settings to connect to a service. |
