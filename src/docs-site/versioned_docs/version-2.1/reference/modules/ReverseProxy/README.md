---
last_update:
  date: 2023-12-03
page_authors:
  - "Hisham Bin Ateya"
  - "Zoltán Lehóczky"
features:
  OrchardCore.ReverseProxy: Reverse Proxy Configuration
---

# Reverse proxy

Enables configuration of hosting scenarios with a reverse proxy, like which HTTP headers to forward.

## Reverse proxy settings configuration

The `OrchardCore.ReverseProxy` module allows the user to use configuration values to override the settings configured from the admin area by calling the `ConfigureReverseProxySettings()` extension method on `OrchardCoreBuilder` when initializing the app.

The following configuration values can be customized:

```json
    "OrchardCore_ReverseProxy": {
      "ForwardedHeaders": "None"
    }
```

For more information please refer to [Configuration](../../core/Configuration/README.md).
