---
features:
  OrchardCore.Https: HTTPS
---

# HTTPS

The module will ensure HTTPS is used when accessing the website. You can force HTTPS on all pages, choose how HSTS is applied, and configure the HTTPS port.

## Recipe configuration

HTTPS settings can be configured using the `Settings` recipe step:

```json
{
  "steps": [
    {
      "name": "settings",
      "HttpsSettings": {
        "StrictTransportSecurityMode": "Disabled",
        "RequireHttps": true,
        "RequireHttpsPermanent": false,
        "SslPort": 443
      }
    }
  ]
}
```

| Property                        | Type    | Description                                                                                  |
|---------------------------------|---------|----------------------------------------------------------------------------------------------|
| `StrictTransportSecurityMode`   | String  | Whether HTTP Strict Transport Security (HSTS) is `Disabled` by default, `Enabled`, or `FromConfiguration` (enabled in Production, disabled otherwise). |
| `RequireHttps`                  | Boolean | Whether to require HTTPS for all requests.                                                   |
| `RequireHttpsPermanent`         | Boolean | Whether to use a permanent (301) redirect for HTTPS redirection.                             |
| `SslPort`                       | Integer | The port number for SSL connections.                                                         |

### `StrictTransportSecurityMode` values

| Value | Behavior |
|-------|----------|
| `Disabled` | Always disables HSTS headers, regardless of environment. |
| `Enabled` | Always enables HSTS headers, regardless of environment. |
| `FromConfiguration` | Enables HSTS automatically in the `Production` environment and disables it in other environments. |

## Videos

This video requires secure connections with HTTPS.

<!-- video:security-https -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/GuGGh5yTkD4" title="HTTPS: Require Secure Connections" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video goes through a checklist for a live Orchard Core site.

<!-- video:go-to-production -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/nS5B2-u_T90" title="Go to Production: A Checklist for a Live Orchard Core Site" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
