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
- Otherwise it builds the file with a `RobotsBuilder`: every `IRobotsHandler` adds groups, rules and sitemaps, in the order of their registration, then the text of every obsolete `IRobotsProvider`, in the reverse order of their registration, is merged in (`RobotsFile.Content`).

`RobotsFile.ReadContentAsync()` returns the text of the file in both cases. The service is scoped, so the endpoint resolves it, and the handlers and providers, on each request.

#### The Builder

A `RobotsBuilder` holds one `RobotsGroup` per user agent, the sitemap addresses and comments, so that several features can add rules to the same group:

- `ForUserAgent("Googlebot")` returns the group of a user agent, and creates it the first time. `ForAllUserAgents()` returns the `*` group, which applies to every robot without a group of its own.
- `Allow(path)`, `Disallow(path)` and `AddRule(name, value)` add rules to a group, and `AddComment(text)` a comment. A rule that the group already has is not added twice.
- `AddSitemap(url)` adds the absolute address of a sitemap, once.
- `Parse(text)` merges text written in the `robots.txt` format: the rules following `User-agent` lines go to the groups of these user agents, the rules written before any `User-agent` line go to the `*` group, `Sitemap` lines go to the sitemaps. Like the parser of Google, a line without a `:` separator is read as a rule when it has a name and a value separated by spaces, such as `Disallow /private`, and is skipped otherwise. Rules following a `User-agent` line without a value apply to no robot, and are skipped. The **Additional rules** of the settings are read this way. Robots combine the groups of the same user agent, so merging them keeps the meaning of the rules.
- `Build()` writes the comments, then the groups in the order they were created, separated by an empty line, then the sitemaps. Lines end with a line feed.

The settings of the **Robots** page are added by the `SiteSettingsRobotsHandler` of the SEO module, and the sitemaps by the `SitemapsRobotsHandler` of the [Sitemaps](../Sitemaps/README.md) module. With the default settings and a sitemap, the file is:

```text
User-agent: *
Disallow: /Admin

Sitemap: https://example.com/sitemap.xml
```

#### Adding Rules

To add rules to the generated file, register an `IRobotsHandler`:

```csharp
public sealed class MyRobotsHandler : IRobotsHandler
{
    public Task BuildAsync(RobotsBuilder builder)
    {
        // Adds a rule to the group that applies to every robot.
        builder.ForAllUserAgents().Disallow("/private/");

        // Keeps a robot out of the whole site.
        builder.ForUserAgent("ExampleBot").Disallow("/");

        return Task.CompletedTask;
    }
}
```

```csharp
services.AddTransient<IRobotsHandler, MyRobotsHandler>();
```

!!! warning
    `IRobotsProvider`, which returns text written in the `robots.txt` format, is obsolete and will be removed in a future version. The text of the registered providers is still merged into the groups with `RobotsBuilder.Parse()`, after the handlers. Implement `IRobotsHandler` instead: a provider returning `Disallow: /private/` becomes a handler calling `builder.ForAllUserAgents().Disallow("/private/")`.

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

## Remote robots.txt settings

With Remote Management enabled, `pomi settings sections show/schema/update robots`
exposes `allowAllAgents`, `disallowAdmin`, and `additionalRules`. It requires API
bearer authentication, `AccessRemoteManagement`, and `ManageSeoSettings`. Omitted
properties retain their values; `additionalRules: null` clears extra rules.
The existing admin editor and public robots provider use the same settings.

A physical `robots.txt` takes precedence. The section reports configuration
ownership and becomes read-only while that file exists, so an update cannot claim
to change an ineffective setting. Generated rules reflect saved settings without
a tenant restart. Verify the public `/robots.txt` response, including the configured
admin prefix. With Sitemaps enabled, `sitemaps-robots` controls sitemap entries.
