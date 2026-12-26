# ContentLocalization (`OrchardCore.ContentLocalization`)

This module allows you to localize your content items.

## LocalizationPart

Attach this part to a content type to manage multiple localized versions of a content item.

## Admin list grouping

This feature registers **Localization set** (`groupBy=LocalizationSet`) for the `Contents` [admin list](../Admin/README.md#grouping-admin-list-rows). Only rows matching the current content filters are grouped; related translations outside those filters are not added. Items without a localization set share one **Not localized** group.

Groups are ordered by localization set, with the **Not localized** group last, and the items of a set by the selected sort. The heading of a set shows the display text of the first item of the group on the page, or **Untitled**. `LocalizationSetIndex` has a record for every content item version, with a null `LocalizationSet` when the item isn't localized, independently of the active-version `LocalizedContentItemIndex`. The migration creates this index and adds the records of the existing content items with a single SQL statement, without loading them. Enabling the feature again adds the records of the content items saved while it was disabled.

The grouping provider joins this index to the filtered content query and orders it by localization set, so translations are contiguous across pages and only the items of the requested page are loaded.

## ContentCulturePicker (`OrchardCore.ContentLocalization.ContentCulturePicker`)

## ContentCulturePicker Feature

The `ContentCulturePicker` feature helps you manage cultures for the frontend.

Enabling this feature results in

- A `ContentRequestCultureProvider` being added as the first method used to determine the current thread culture.
    This Provider will set the thread culture based on the ContentItem that matches the current url.

The `ContentCulturePicker` selects the url to redirect using the following rules

- If the `ContentItem` has a related ContentItem for the selected culture, it redirects to that Item.
- OR If a HomePage is specified, attempts to find a Localization of the Homepage `ContentItem` for the current culture.
- OR redirects to the current page.

### Localization Cookie

By default, the `ContentCulturePicker` sets a cookie for the `CookieRequestCultureProvider`. This can be disabled in the  `Settings/Localization/Content Culture Picker` settings page.

The cookie is `HttpOnly`, as it is only read on the server, and it is marked as `Secure` when the request is served over HTTPS.

The `ContentRequestCultureProvider` can set the cookie based on the ContentItem that matches the current url. This setting can be edited in the  `Settings/Localization/Content Culture` settings page.

#### Recipe Step

The cookie can be set during recipes using the settings step. Here is a sample step:

```json
{
  "name": "settings",
  "ContentCulturePickerSettings": {
    "SetCookie": true
  },
  "ContentRequestCultureProvider": {
      "SetCookie": true
  }
}
```

## Liquid filters

### `switch_culture_url`

Returns the URL of the Action that switches cultures.

Input

```liquid
{{ Model.Culture.Name | switch_culture_url }}
```

Output

```text
/Loc1/RedirectToLocalizedContent?targetculture=fr&contentItemUrl=%2Fblog
```

### `localization_set`

Returns the content item in the specified culture (defaults to request culture).

Input

```liquid
{{ Model.ContentItem.Content.LocalizationPart.LocalizationSet | localization_set: "en" }}
```

Output

```text
Title
```

## Recipe Configuration

Content localization settings can be configured using the `Settings` recipe step:

```json
{
  "steps": [
    {
      "name": "settings",
      "ContentCulturePickerSettings": {
        "RedirectToHomepage": false,
        "SetCookie": true
      },
      "ContentRequestCultureProviderSettings": {
        "SetCookie": false
      }
    }
  ]
}
```

### ContentCulturePickerSettings

| Property             | Type    | Description                                                                |
|----------------------|---------|----------------------------------------------------------------------------|
| `RedirectToHomepage` | Boolean | Whether to redirect to the homepage when switching cultures.               |
| `SetCookie`          | Boolean | Whether to set a cookie to remember the selected culture. Default: `true`. |

### ContentRequestCultureProviderSettings

| Property    | Type    | Description                                          |
|-------------|---------|------------------------------------------------------|
| `SetCookie` | Boolean | Whether to set a cookie with the determined culture. |

## Configuration

The following configuration is used by default and can be customized:

```json
{
  "OrchardCore": {
    "ContentLocalization": {
      "CulturePickerOptions": {
        "CookieLifeTime": 14 // Set the culture picker cookie life time (in days).
      }
    }
  }
}
```

## Videos

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/cwKa1OA48-4" title="YouTube video player" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video adds localized content and Razor Pages to sitemaps.

<!-- video:sitemaps-localized-and-razor-pages -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/1nxII1bpURA" title="Sitemaps for Localized Content and Razor Pages" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video translates your content items.

<!-- video:content-localization -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/PwSZisXmZ18" title="Content Localization: Translate Your Content Items" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video lets visitors switch languages with the content culture picker.

<!-- video:content-culture-picker -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/nYACOGIK6Dc" title="Content Culture Picker: Let Visitors Switch Languages" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video builds a multilingual site with cultures, translations and a culture picker.

<!-- video:build-a-multilingual-site -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/MSiqqhyG7sw" title="Build a Multilingual Site: Cultures, Translations and a Picker" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
