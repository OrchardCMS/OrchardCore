---
last_update:
  date: 2026-05-23
page_authors:
  - "Hisham Bin Ateya"
  - "Mike Alhayek"
  - "Zoltán Lehóczky"
  - "Gábor Domonkos"
features:
  OrchardCore.Seo: SEO
---

# SEO

Provides Search Engine Optimization (SEO) features:

- Meta description, keywords, robots, and custom meta tags
- Canonical URL
- [Open Graph](https://ogp.me/) metadata
- [Twitter Card Tags](https://developer.twitter.com/en/docs/twitter-for-websites/cards/overview/markup)
- [Google schema](https://developers.google.com/search/docs/advanced/structured-data/intro-structured-data)

## `robots.txt` file

Starting at version 1.7, the feature of creating a robots.txt file via site settings was introduced. This feature allows website owners to easily define the directives for search engine crawlers and other web robots accessing their site. By default, the following settings are provided in the robots.txt file:

    User-agent: *
        This directive applies to all web robots.
    Disallow: /Admin/
        This directive specifies that web robots should not access the /admin directory, which is commonly used for administrative purposes.

These default settings aim to provide a basic configuration that ensures search engines can access the necessary files and directories while restricting access to sensitive areas of the site. However, website owners can modify these settings according to their specific requirements by navigating to the admin dashboard then **Settings** → **Search** → **Search Engine Optimization** → **Robots**.

:::note

If the [Sitemaps](../Sitemaps/README.md) feature is enabled, all sitemap indexes and sitemaps are added to the `robots.txt` by default.

:::

:::warning

If the site's [filesystem](../Tenants/README.md#static-file-provider-feature) contains a `robots.txt`, this file will take precedence and the site settings to generate the files will be ignored.

:::

## Recipe configuration

SEO settings can be configured using the `Settings` recipe step:

```json
{
  "steps": [
    {
      "name": "settings",
      "RobotsSettings": {
        "AllowAllAgents": true,
        "DisallowAdmin": true,
        "AdditionalRules": "Disallow: /private/"
      }
    }
  ]
}
```

| Property          | Type    | Description                                                   |
|-------------------|---------|---------------------------------------------------------------|
| `AllowAllAgents`  | Boolean | Whether to allow all user agents. Default: `true`.            |
| `DisallowAdmin`   | Boolean | Whether to disallow crawling the admin area. Default: `true`. |
| `AdditionalRules` | String  | Additional custom rules appended to the robots.txt file.      |

## Video

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/bDf96bg-mBU" title="SEO module - Orchard Core Demo" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/IchtAdYQF7g" title="Settings to create robots txt file from site settings - Orchard Core Demo" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share" allowfullscreen></iframe>
