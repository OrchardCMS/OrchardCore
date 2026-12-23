---
last_update:
  date: 2026-05-23
page_authors:
  - "Hisham Bin Ateya"
  - "Mike Alhayek"
  - "James Pretorius"
  - "Gábor Domonkos"
features:
  OrchardCore.Security: Security
---

# Security

This module adds `HTTP` headers to follow security best practices.

## Security settings

Enabling the `OrchardCore.Security` module will allow the user to set the following settings:

| Setting                 | Description                                             |
|-------------------------|---------------------------------------------------------|
| `ContentSecurityPolicy` | Gets or sets the `Content-Security-Policy` HTTP header. |
| `ContentTypeOptions`    | Gets or sets the `X-Content-Type-Options` HTTP header.  |
| `PermissionsPolicy`     | Gets or sets the `Permissions-Policy` HTTP header.      |
| `ReferrerPolicy`        | Gets or sets the `Referrer-Policy` HTTP header.         |

:::note

The `Content-Security-Policy` HTTP header contains the `frame-ancestors` directive which obsoleted the `X-Frame-Options` HTTP header.

:::

## Recipe configuration

Security settings can be configured using the `Settings` recipe step:

```json
{
  "steps": [
    {
      "name": "settings",
      "SecuritySettings": {
        "ContentTypeOptions": "nosniff",
        "ReferrerPolicy": "no-referrer",
        "ContentSecurityPolicy": {
          "default-src": "'self'",
          "script-src": "'self' 'unsafe-inline'"
        },
        "PermissionsPolicy": {
          "camera": "()",
          "microphone": "()"
        }
      }
    }
  ]
}
```

| Property                | Type   | Description                                                       |
|-------------------------|--------|-------------------------------------------------------------------|
| `ContentTypeOptions`    | String | The X-Content-Type-Options header value.                          |
| `ReferrerPolicy`        | String | The Referrer-Policy header value.                                 |
| `ContentSecurityPolicy` | Object | The Content-Security-Policy header directives as key-value pairs. |
| `PermissionsPolicy`     | Object | The Permissions-Policy header directives as key-value pairs.      |

## Security settings configuration

The `OrchardCore.Security` module allows the user to use configuration values to override the `AdminSettings` by calling `ConfigureSecuritySettings()` extension method.

The following configuration values can be customized:

```json
{
  "OrchardCore_Security": {
    "ContentSecurityPolicy": {},
    "PermissionsPolicy": {
      "fullscreen": "self"
    },
    "ReferrerPolicy": "no-referrer"
  }
}
```

For more information please refer to [Configuration](../Configuration/README.md).

## Video

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/nYfNq8sTIAg" title="Security Module - Orchard Core Demo" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
