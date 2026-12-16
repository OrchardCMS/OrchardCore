# ReCaptcha (`OrchardCore.ReCaptcha`)

The OrchardCore.ReCaptcha module can be used to prevent robots from abusing your OrchardCore website.

## Configuration

Google reCAPTCHA is an [integration](../Integrations/README.md) provider of the `Captcha` type, with a single integration. Create an account with Google to get a site key and a secret key (<https://developers.google.com/recaptcha/>), then configure the **Google reCAPTCHA** integration from **Tools → Integrations**: **Configure Integrations**, then **Configure** under **Google reCAPTCHA**. See [Security](../../../user-manual/settings/security.md#protect-sign-in-and-forms-with-recaptcha) in the User Manual.

The module has these features:

| Feature | Description |
| --- | --- |
| **Google reCAPTCHA Integration UI** (`OrchardCore.ReCaptcha.UI`) | Hidden, enabled with the **Integrations** feature (`EnabledWithDependencies`). Exposes the `Captcha` integration type, the editor of the reCAPTCHA integration and the description of its secret key. |
| **Google reCAPTCHA** (`OrchardCore.ReCaptcha`) | The integration provider, not listed on the Features page. Registers the reCAPTCHA services, the `reCaptcha` tag helper and shape, and reads `ReCaptchaSettings` from the enabled reCAPTCHA integration. It's enabled when the integration is saved, or as a dependency of **ReCaptcha Users**. |
| **ReCaptcha Users** (`OrchardCore.ReCaptcha.Users`) | Protects the login, registration, forgot password and reset password forms. |

The settings of the integration are stored as `ReCaptchaSettings`:

| Property | Type | Description |
| --- | --- | --- |
| `SiteKey` | String | The reCAPTCHA site key. **Required.** |
| `SecretKey` | String | The reCAPTCHA secret key, protected with Data Protection (purpose `OrchardCore.ReCaptcha.SecretKey`), and written in clear text in the configuration or in a recipe. **Required** unless `SecretKeySecretName` is set. |
| `SecretKeySecretName` | String | The name of a [secret](../Secrets/README.md) holding the secret key, used instead of `SecretKey`. The suggested name is `ReCaptcha.{Integration}.SecretKey`. |
| `ReCaptchaScriptUri` | String | The URI of the reCAPTCHA JavaScript file. Defaults to `https://www.google.com/recaptcha/api.js`. |
| `ReCaptchaApiUri` | String | The URI of the reCAPTCHA verification API. Defaults to `https://www.google.com/recaptcha/api/`. |

The options refresh, without reloading the tenant, when the integration is saved, enabled, disabled or deleted. Read them with `IOptionsMonitor<ReCaptchaSettings>`: the secret key of the options is the clear value.

### Users protection

You can enable this feature in the admin section and your login pages will be protected against robots.
The feature will use the IP address of the request to count the number of login attempts.
When the threshold for login attempts are broken, a captcha is shown on the login page preventing robots from making any further requests.

### Forms

You can add protection from robots to forms by including the reCaptcha field when you design a form.

### Workflow

You can add a validate ReCaptcha task in your workflow.
You can use this to validate the captcha that you show on your OrchardCore.Forms form.

### Manual validation

You can decorate your controllers with [ValidateReCaptcha] attribute.
This attribute works in tandem with the <recaptcha /> HTML element, both need to be configured.
The standard mode is PreventAbuse, this will show the captcha when a robot is suspected.
The mode AlwaysShow, always shows the captcha on the page.
If you have a requirement to display the captcha in a specific language, you can use the language property to set it to desired language using either the culture string or the two letter ISO code of the language.

## Extending the module

If you have requirements that you have to protect against robots using another method than IP address,
you can create your own implementation of the IDetectRobots interface and it will join the robot detectors.

## Using with a form post with Content-Type = "application/json" from a javascript framework

The ReCaptcha API uses the data-callback attribute to return the token generated when validating the ReCaptcha widget. This allows posting that token from an Angular or Vue.js form post. If you want to validate the ReCaptcha from the Workflow task, you will need to pass the token in the header of your request as "g-recaptcha-response".

## Shapes

### ReCaptcha

Display for a reCaptcha challenge if the service is configured.

=== "Liquid"

    ``` liquid
    {% shape "ReCaptcha", language: "en-US" %}
    ```

=== "Razor"

    ``` html
    <shape type="ReCaptcha" language="en-US" />
    ```

## Recipe Configuration

The reCAPTCHA integration is created, or updated when it exists, with the `Integrations` recipe step, see [Integrations](../Integrations/README.md#recipes):

```json
{
  "steps": [
    {
      "name": "Integrations",
      "Integrations": [
        {
          "Name": "Google reCAPTCHA",
          "ProviderName": "OrchardCore.ReCaptcha",
          "IsEnabled": true,
          "Properties": {
            "ReCaptchaSettings": {
              "SiteKey": "your-site-key",
              "SecretKeySecretName": "ReCaptcha.Google-reCAPTCHA.SecretKey"
            }
          }
        }
      ]
    }
  ]
}
```

The secret key can also be written in clear text in `SecretKey`, and is protected by the step. The `ReCaptchaSettings` of the `Settings` recipe step are no longer read.

## Configuration of the integration

The integration can be defined in the `OrchardCore:Integrations` section of the configuration, see [Integrations](../Integrations/README.md#configuration):

```json
{
  "OrchardCore": {
    "Integrations": {
      "recaptcha": {
        "Name": "Google reCAPTCHA",
        "ProviderName": "OrchardCore.ReCaptcha",
        "Properties": {
          "ReCaptchaSettings": {
            "SiteKey": "your-site-key",
            "SecretKey": "your-secret-key"
          }
        }
      }
    }
  }
}
```

## ReCaptcha Settings Configuration

The `OrchardCore.ReCaptcha` module also allows the user to use configuration values to override the settings of the integration by calling the `ConfigureReCaptchaSettings()` extension method on `OrchardCoreBuilder` when initializing the app.

The following configuration values can be customized:

```json
{
  "OrchardCore": {
    "ReCaptcha": {
      "SiteKey": "",
      "SecretKey": "",
      "ReCaptchaScriptUri": "",
      "ReCaptchaApiUri": ""
    }
  }
}
```

## Migrating from the site settings

The reCAPTCHA keys used to be kept in the site settings, edited under **Settings → Security → reCaptcha** with the `ManageReCaptchaSettings` permission, and exported by the **ReCaptcha settings** deployment step. These were removed. When a site is upgraded, the `OrchardCore.ReCaptcha` feature, which keeps its identifier, enables the **Integrations** feature and creates an enabled **Google reCAPTCHA** integration from the `ReCaptchaSettings` site settings when a key is set, protecting the secret key. The site settings are left in place, but no longer read. See [Migrating from settings to integrations](../Integrations/README.md#migrating-from-settings-to-integrations).
