# Data Localization (`OrchardCore.DataLocalization`)

This module provides a database-backed localization system for translating dynamic content that cannot be handled by static PO files, such as:

- Content Type, Content Part and Content Field display names
- Permission descriptions that are not translated with PO files, and permission categories
- Any custom dynamic strings via `ILocalizationDataProvider`

## Features

- **Translation Editor**: Vue3-based admin UI to edit translations per culture
- **Statistics Dashboard**: Track translation progress by culture and category
- **Per-Culture Permissions**: Assign translation rights to specific cultures
- **Extensible Providers**: Add custom data sources via `ILocalizationDataProvider`

## Getting Started

1. Enable the **Data Localization** feature in the admin under **Tools → Features**
2. Navigate to **Settings → Localization → Dynamic translations** in the admin menu
3. Select a culture from the dropdown
4. Edit translations for each category (Permissions, Content Types, etc.)
5. Use the **Statistics** page to track translation progress

## Default translations

Orchard Core provides default translations of the data strings that its setup recipes create, such as the display names of the content types and content fields of the Blog and Agency recipes, and the items of their admin menus. The translation packages (`OrchardCore.Translations.*`) carry them in their PO files, next to the translations of the static strings.

A data string is translated in the current culture with, in this order:

1. The translation that the site stores in Data Localization for the culture.
2. The default translation of the culture.
3. When the site falls back to parent cultures, the same two for the parent culture, then its parent. For instance, a default `fr-CA` translation is used before a `fr` translation of the site. The site falls back when **Fall back to parent culture(s)** is checked in **Settings → Localization → Cultures** (`RequestLocalizationOptions.FallBackToParentUICultures`), which is not the default. As the translation packages mostly translate cultures without a region, such as `fr`, a site whose culture is `fr-FR` only uses their default translations with this setting.
4. Otherwise, the string itself.

The **Localization** feature (`OrchardCore.Localization`) registers the `IDataLocalizer`, so the default translations are used as soon as it is enabled, even without Data Localization. The **Data Localization** feature adds the translations of the site, which replace the default ones, and the screens to edit them. Without the Localization feature, `IDataLocalizer` returns every string untranslated.

### Default translations in PO files

A PO entry is a default translation of a data string when its `msgctxt` is the data localization context of the string prefixed with `data:` (`Constants.PortableObjectContextPrefix`), and its `msgid` is the string:

```text
msgctxt "data:Content Types"
msgid "Blog Post"
msgstr "Billet de blog"

msgctxt "data:Content Fields:BlogPost"
msgid "Subtitle"
msgstr "Sous-titre"
```

The entries can be in any PO file that the Localization feature loads, see [PO files locations](../Localize/README.md#po-files-locations), so a module or a theme provides the default translations of the data strings that its own recipes and migrations create, in its own PO files. The entries of all the files are merged: when several files translate the same string in the same context, the last one loaded is used.

### The data translations templates

Each module or theme of Orchard Core that creates data strings has a `<Project>.DataTranslations.pot` template next to its project file, from which its default translations are translated. It is separate from the `<Project>.pot` template of its static strings, which is generated from the source code. For instance, `TheBlogTheme.DataTranslations.pot` lists the content types, content fields and admin menu items of the Blog recipe, and `OrchardCore.Menu.DataTranslations.pot` lists the content types that the migrations of the Menu module create. A string that several projects create, such as the "Page" content type of the Blog and Agency recipes, is in the template of each of them. Follow the same principle in your own modules and themes.

Together, the templates list the strings that the Data Localization editor lists on a site set up with each setup recipe, except the permission descriptions and categories, which are templates filled with data, such as "Edit Blog Post" or "Manage French (France) translations".

The `DataTranslationsTemplateTests` test sets up a site with each setup recipe and fails when a template is out of date, for instance when a recipe adds or renames a content type. Update the templates with the same test, with the `ORCHARDCORE_UPDATE_DATA_TRANSLATIONS` environment variable set to `true`, and commit them. When the migrations or the content parts of a module create a new string, first add the string to the `s_moduleStrings` field of the test, with the name of the module:

```bash
ORCHARDCORE_UPDATE_DATA_TRANSLATIONS=true dotnet test test/OrchardCore.Tests/OrchardCore.Tests.csproj --filter-method "*.Templates_SetupRecipes_ListTheirDataStrings"
```

## Admin UI

### Translation Editor

The translation editor displays all translatable strings grouped by category:

- **Culture Selector**: Choose which culture to edit translations for
- **Search**: Filter strings by original text or translation
- **Category Filter**: Focus on a specific category
- **Missing only**: Show only the strings that are shown untranslated in the culture
- **Auto-save**: Toggle automatic saving (enabled by default, saves after 2 seconds of inactivity)
- **Save Button**: Manually save all changes

When the site has no translation of a string, its input shows, as a placeholder, the translation used instead: the default translation of the culture or, when the site falls back to parent cultures, the translation of a parent culture. Such a string counts as translated, in the editor and in the statistics. Clearing a translation of the site, or saving a blank one, brings the string back to it.

Each category is displayed as an accordion section showing:

- The original string (key)
- An input field for the translated value
- Translation progress indicators

### Statistics Dashboard

The statistics dashboard shows translation completion progress:

- **Overall progress**: Total translation progress across all cultures
- **By Culture**: Progress bar and completion count for each supported culture
- **By Category**: Detailed breakdown per category for a selected culture

Progress bars are color-coded:

- 🟢 Green (≥75%): Good progress
- 🟡 Yellow (25-74%): In progress
- 🔴 Red (<25%): Needs attention

## Permissions

| Permission                     | Description                                                                 |
|--------------------------------|-----------------------------------------------------------------------------|
| `ViewTranslations`             | View translations and statistics (read-only access)                         |
| `ManageTranslations`           | Edit translations for all cultures                                          |
| `ManageTranslations_{culture}` | Edit translations for a specific culture (e.g., `ManageTranslations_fr-FR`) |

### Permission Hierarchy

```
ViewTranslations                      (Read-only access)
ManageTranslations                    (Full edit access - implies ViewTranslations)
├── ManageTranslations_fr-FR          (Edit French - implies ViewTranslations)
├── ManageTranslations_es-ES          (Edit Spanish - implies ViewTranslations)
└── ManageTranslations_{culture}      (Dynamically generated per supported culture)
```

### Default Role Assignments

- **Administrator**: `ManageTranslations` (full access)
- **Editor**: `ViewTranslations` (read-only)

### Assigning Culture-Specific Permissions

To allow a user to only edit translations for a specific culture:

1. Go to **Access control → Roles**
2. Edit the desired role
3. Under **Data Localization**, check the culture-specific permission (e.g., "Manage fr-FR translations")

## Built-in Data Providers

The module includes these built-in `ILocalizationDataProvider` implementations:

### Admin Menu Provider

Provides admin menu display names for translation.

Admin menu providers, including content-type admin menu nodes, require both `OrchardCore.DataLocalization` and `OrchardCore.AdminMenu`. Content type and content field display names remain available for translation when `OrchardCore.Contents` and `OrchardCore.DataLocalization` are enabled, even if `OrchardCore.AdminMenu` is disabled.

- **Context**: `Admin Menus` or `Admin Menus:{menuName}`
- **Strings**: Names of the admin menus, and texts of their items at any level: links, placeholders, the content types of the **Content Types** items, including all of them when **Show all content types** is checked, and the parent items of the **Lists** items. The content items of the **Lists** items aren't listed and don't use the context of the menu, as their titles are content, see [Content Localization](../ContentLocalization/README.md)
- **Renaming a menu**: The `MenuName` of the items of a menu is set to the name of the menu each time it is saved, by the admin or by the `AdminMenu` recipe step. When the name changes, the translations of the site move from the context of the previous name to the one of the new name, or are copied when another menu still has the previous name. A translation that the new context already has is kept. The name of the menu itself is a new string to translate, in the `Admin Menus` context. The default translations of PO files don't follow a renamed menu, as their context holds the name that the recipe gives to it

### Content Type Provider

Provides the display names of content types and of their parts for translation.

- **Context**: `Content Types`
- **Strings**: Display names of all content types, and of the parts attached to them

### Content Field Provider

Provides content field display names for translation.

- **Context**: `Content Fields:{fieldName}`
- **Strings**: Display names of all content fields

### Permissions Provider

Provides permission descriptions and categories for translation.

- **Context**: `Permissions` or `Permissions:{groupName}`
- **Strings**: The categories of the permissions, and the descriptions that are not templates and have no PO translation context. Descriptions created with `LocalizationSource.Create(description, typeof(DeclaringType))` are translated with PO files and are not listed. See [Declaring permissions](../Roles/README.md#declaring-permissions).

### Search Provider

Provides search-related strings for translation.

- **Context**: `Search`
- **Strings**: Display names of all search-related items

### User Task Actions Provider

Provides the actions of the **User Task Event** activities of the workflows. They are displayed as the buttons of the content item editor, such as **Approve and save**, and as the outcomes of the activity in the workflow editor. Requires `OrchardCore.Workflows`, `OrchardCore.Contents` and `OrchardCore.Roles`.

- **Context**: `User Task Actions`
- **Strings**: The actions of all the **User Task Event** activities of the workflow types

### Tabs and Cards Providers

Provide the tab and card names that placement groups editor shapes into and that are supplied by data, whose captions are displayed translated. See [Translating tab and card names](../Placement/README.md#translating-tab-and-card-names).

- **Context**: `Tabs and Cards`
- **Strings**: The tab and card names of the `placement.json` files of the enabled modules and themes. The Placements module adds the names of the stored placement rules, and the Users module the tabs of the custom user settings. The tabs and cards that drivers name with a `LocalizationSource`, such as `.Card(CommonLocalizationSources.General)`, are translated with PO files and aren't listed.

A data translation of a name takes precedence over the PO translation of a driver that names the same group. A string that several providers list, such as a tab name set both by a placement file and by a stored placement rule, is shown once in the translation editor and counted once in the statistics.

## Creating Custom Providers

Implement `ILocalizationDataProvider` to add your own translatable strings:

```csharp
using OrchardCore.Localization.Data;

public class MyCustomLocalizationDataProvider : ILocalizationDataProvider
{
    public Task<IEnumerable<DataLocalizedString>> GetDescriptorsAsync()
    {
        var strings = new List<DataLocalizedString>
        {
            new DataLocalizedString("My Category", "Hello World", string.Empty),
            new DataLocalizedString("My Category", "Welcome Message", string.Empty),
        };

        return Task.FromResult<IEnumerable<DataLocalizedString>>(strings);
    }
}
```

Register in your module's `Startup.cs`:

```csharp
public override void ConfigureServices(IServiceCollection services)
{
    services.AddScoped<ILocalizationDataProvider, MyCustomLocalizationDataProvider>();
}
```

The strings will automatically appear in the Translation Editor under your specified category.

### Localization Key Guidelines

!!! warning "Important"
    The localization **key** (the `name` parameter in `DataLocalizedString`) should always be a **human-readable display value**, not a technical identifier.

When a translation does not exist for the current culture, `IDataLocalizer` returns the **key itself** as the displayed value. This means:

| Key Type        | Example Key              | Displayed if untranslated | Result                   |
|-----------------|--------------------------|---------------------------|--------------------------|
| ✅ Display value | `"Welcome Message"`      | `Welcome Message`         | Good - readable          |
| ❌ Technical ID  | `"welcome_msg_001"`      | `welcome_msg_001`         | Bad - confusing to users |
| ❌ Code constant | `"CONTENT_TYPE_ARTICLE"` | `CONTENT_TYPE_ARTICLE`    | Bad - not user-friendly  |

**Best practices:**

1. Use the actual display text as the key (e.g., `"Article"`, `"Manage Users"`)
2. Use the context parameter to disambiguate keys that might conflict (e.g., context `"Content Types"` vs `"Permissions"`)
3. If you have technical identifiers, map them to display values before creating the `DataLocalizedString`

**Example - Correct approach:**

```csharp
// Good: Key is the display value
new DataLocalizedString("Menu Items", "Dashboard", string.Empty)
new DataLocalizedString("Menu Items", "User Settings", string.Empty)
```

**Example - Incorrect approach:**

```csharp
// Bad: Key is a technical identifier - will display "menu.dashboard" if untranslated
new DataLocalizedString("Menu Items", "menu.dashboard", string.Empty)
```

## Recipe Step

Import/export translations via recipes:

### Import Translations

```json
{
  "name": "Translations",
  "Translations": {
    "fr-FR": [
      { "Context": "Permissions", "Key": "Manage HTTPS", "Value": "Gérer HTTPS" },
      { "Context": "Content Types", "Key": "Article", "Value": "Article" }
    ],
    "es-ES": [
      { "Context": "Permissions", "Key": "Manage HTTPS", "Value": "Gestionar HTTPS" }
    ]
  }
}
```

### Deployment Step

Use the **All Data Translations** deployment step to export all translations for backup or transfer between environments.

## When to Use

| Use Case                         | Recommended Approach                     |
|----------------------------------|------------------------------------------|
| Static UI strings in views/code  | PO files (`OrchardCore.Localization`)    |
| Content type/field display names | Data Localization                        |
| Permission descriptions          | Data Localization                        |
| Admin menu items                 | Data Localization (with custom provider) |
| User-defined content             | `OrchardCore.ContentLocalization` module |
| Database-stored dynamic strings  | Data Localization (with custom provider) |

## API Reference

### ILocalizationDataProvider

```csharp
public interface ILocalizationDataProvider
{
    Task<IEnumerable<DataLocalizedString>> GetDescriptorsAsync();
}
```

### DataLocalizedString

```csharp
public class DataLocalizedString
{
    public DataLocalizedString(string context, string name, string value);
    
    public string Context { get; }  // Category/group name
    public string Name { get; }     // Original string (key)
    public string Value { get; }    // Translated value
}
```

### ITranslationsManager

```csharp
public interface ITranslationsManager
{
    Task<TranslationsDocument> LoadTranslationsDocumentAsync();
    Task<TranslationsDocument> GetTranslationsDocumentAsync();
    Task RemoveTranslationAsync(string name);
    Task UpdateTranslationAsync(string name, IEnumerable<Translation> translations);
}
```

### IDataTranslationStore

```csharp
public interface IDataTranslationStore
{
    Task MoveContextAsync(string context, string newContext, bool keepOriginals = false);
}
```

Use this service, defined in `OrchardCore.Abstractions`, in a module whose data localization contexts are built from a name that can change, to keep the translations of the site when it does. It is only registered when the Data Localization feature is enabled, so inject an `IEnumerable<IDataTranslationStore>` when the feature is optional.

## Caching

Translations are cached by the `LocalizationManager`. When translations are updated through the admin UI, the cache is automatically invalidated. If you update translations programmatically, you may need to signal a cache refresh.

## Dependencies

- `OrchardCore.Localization` - Required for culture support and base localization infrastructure

## Using IDataLocalizer in Views

To display translated dynamic strings in Razor views, inject `IDataLocalizer`:

```cshtml
@using OrchardCore.Localization.Data
@inject IDataLocalizer D

<h1>@D["Article", "Content Types"]</h1>
<p>@D["Manage HTTPS", "Permissions"]</p>
```

### HTML Encoding

`DataLocalizedString` converts implicitly to `string`. When used with Razor's `@` syntax, the output is **automatically HTML-encoded**, making it safe against XSS attacks. Translated values should contain plain text only, not HTML markup.

```cshtml
@* Safe - HTML encoded automatically *@
<span>@D["My String", "My Context"]</span>

@* If you need the raw value (rare) *@
@{
    string translated = D["My String", "My Context"];
}
```

### Comparison with IStringLocalizer

| Feature       | `IStringLocalizer` (T) | `IDataLocalizer` (D)                            |
|---------------|------------------------|-------------------------------------------------|
| Source        | PO files (static)      | Database, then default translations of PO files |
| HTML encoding | Auto-encoded by Razor  | Auto-encoded by Razor                           |
| Pluralization | Supported              | Not supported                                   |
| Arguments     | `T["Hello {0}", name]` | `D["Hello {0}", "Context", name]`               |
| Use case      | Static UI strings      | Dynamic data (content types, permissions)       |

## Liquid filters

For more information on using data locaization filters in Liquid templates, see the [Liquid Localization filters documentation](../Liquid/README.md#localization-filters).

## Video

This video translates content type names and other site data.

<!-- video:data-localization -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/E3XMB-lN80Q" title="Dynamic Translations: Translate Type Names and Other Site Data" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

## Remote management API

The [Localization API](../../api/localization/README.md) exposes culture settings,
registered JavaScript UI strings, and database-backed dynamic translations through
OpenAPI. The `pomi localization` command group exposes culture and settings
management only; UI strings and dynamic translations remain HTTP API operations.
These operations use the existing culture and translation permissions. See the API page for a CLI walkthrough, feature
requirements, culture selection, and the distinction between PO catalogs and
dynamic translations.
