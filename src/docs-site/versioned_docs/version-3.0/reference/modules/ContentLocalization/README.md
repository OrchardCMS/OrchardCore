---
last_update:
  date: 2026-05-23
page_authors:
  - "Hisham Bin Ateya"
  - "Antoine Griffard"
  - "Mike Alhayek"
  - "Gábor Pór"
  - "Jean-Thierry Kéchichian"
  - "Jean-Philippe Tissot"
features:
  OrchardCore.ContentLocalization: Content Localization
  OrchardCore.ContentLocalization.ContentCulturePicker: Content Culture Picker
  OrchardCore.ContentLocalization.Sitemaps: Localized Content Item Sitemaps
---

# Content localization

This module allows you to localize your content items.

## LocalizationPart

Attach this part to a content type to manage multiple localized versions of a content item.

## ContentCulturePicker {#contentculturepicker-orchardcorecontentlocalizationcontentculturepicker}

**Feature ID:** `OrchardCore.ContentLocalization.ContentCulturePicker`

## ContentCulturePicker feature

The `ContentCulturePicker` feature helps you manage cultures for the frontend.

Enabling this feature results in

- A `ContentRequestCultureProvider` being added as the first method used to determine the current thread culture.
    This Provider will set the thread culture based on the ContentItem that matches the current url.

The `ContentCulturePicker` selects the url to redirect using the following rules

- If the `ContentItem` has a related ContentItem for the selected culture, it redirects to that Item.
- OR If a HomePage is specified, attempts to find a Localization of the Homepage `ContentItem` for the current culture.
- OR redirects to the current page.

### Localization cookie

By default, the `ContentCulturePicker` sets a cookie for the `CookieRequestCultureProvider`. This can be disabled in the  `Settings/Localization/Content Culture Picker` settings page.

The `ContentRequestCultureProvider` can set the cookie based on the ContentItem that matches the current url. This setting can be edited in the  `Settings/Localization/Content Culture` settings page.

#### Recipe step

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

## Recipe configuration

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
    "OrchardCore_ContentLocalization_CulturePickerOptions": {
     "CookieLifeTime": 14 // Set the culture picker cookie life time (in days).
    }
  }
}
```

## Video

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/cwKa1OA48-4" title="Creating a multi-language Orchard Core site with Content Localization - Dojo Course 3 (18)" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
