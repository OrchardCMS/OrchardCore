# SEO (`OrchardCore.Seo`)

Provides Search Engine Optimization (SEO) features:

- Meta description, keywords, robots, and custom meta tags
- Canonical URL
- [Open Graph](https://ogp.me/) metadata
- [Twitter Card Tags](https://developer.twitter.com/en/docs/twitter-for-websites/cards/overview/markup)
- [Google schema](https://developers.google.com/search/docs/advanced/structured-data/intro-structured-data)

## `robots.txt` File

Starting at version 1.7, the feature of creating a robots.txt file via site settings was introduced. This feature allows website owners to easily define the directives for search engine crawlers and other web robots accessing their site. By default, the following settings are provided in the robots.txt file:

    User-agent: *
        This directive applies to all web robots.
    Disallow: /Admin/
        This directive specifies that web robots should not access the /admin directory, which is commonly used for administrative purposes.

These default settings aim to provide a basic configuration that ensures search engines can access the necessary files and directories while restricting access to sensitive areas of the site. However, website owners can modify these settings according to their specific requirements by navigating to the admin dashboard then **Settings → Search → Search engine optimization → Robots**.

!!! note
    If the [Sitemaps](../Sitemaps/README.md) feature is enabled, all sitemap indexes and sitemaps are added to the `robots.txt` by default.

!!! warning
    If the site's [filesystem](../Tenants/README.md#static-file-provider-feature) contains a `robots.txt`, this file will take precedence and the site settings to generate the files will be ignored.

The **Preview** card of the **Robots** settings shows the file exactly as `/robots.txt` serves it, and says so when the static file is served.

!!! tip
    A robot follows only the most specific `User-agent` group that matches it. When the **Additional rules** add a group for a robot, such as `User-agent: Googlebot`, that robot ignores the rules of the `User-agent: *` group, including `Disallow: /Admin`, so repeat them in its group when they should still apply.

### Building the File

The `robots.txt` file is built by `IRobotsFileService`, which both the `/robots.txt` endpoint and the preview use:

- When an `IStaticFileProvider` serving files at the root of the tenant has a `robots.txt` file, for instance the one of the [Static File Provider](../Tenants/README.md#static-file-provider-feature) feature, it returns that file (`RobotsFile.IsStaticFile` and `RobotsFile.StaticFile`), and the endpoint serves it. Providers with a virtual path base (`IVirtualPathBaseProvider`), like the media, are skipped, since they serve their files under that path.
- Otherwise it calls every registered `IRobotsProvider`, in the reverse order of their registration, trims the content each one returns, skips the empty ones, and joins them, one per line (`RobotsFile.Content`).

`RobotsFile.ReadContentAsync()` returns the text of the file in both cases. The service is scoped, so the endpoint resolves it, and the providers, on each request.

To add lines to the generated file, register an `IRobotsProvider`. Since the providers registered last come first in the file, make the content of a provider stand on its own, such as a whole `User-agent` group or `Sitemap` lines, instead of rules that belong to the group of another provider:

```csharp
public sealed class MyRobotsProvider : IRobotsProvider
{
    public Task<string> GetContentAsync()
        => Task.FromResult("User-agent: ExampleBot" + Environment.NewLine + "Disallow: /");
}
```

```csharp
services.AddTransient<IRobotsProvider, MyRobotsProvider>();
```

The settings of the **Robots** page are written by the `SiteSettingsRobotsProvider` of the SEO module, and the sitemaps by the `SitemapsRobotsProvider` of the [Sitemaps](../Sitemaps/README.md) module.

## Recipe Configuration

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

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/bDf96bg-mBU" title="YouTube video player" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/IchtAdYQF7g" title="YouTube video player" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share" allowfullscreen></iframe>

This video sets the titles, descriptions and social sharing cards of your pages.

<!-- video:seo-meta -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/n0WUFjJtl0w" title="SEO Meta: Titles, Descriptions and Social Sharing Cards" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video tells search engines what to crawl with the robots.txt file.

<!-- video:seo-robots -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/BDJ5ziPIOL8" title="Robots: Tell Search Engines What to Crawl" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
