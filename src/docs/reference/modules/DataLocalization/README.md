# Data Localization (`OrchardCore.DataLocalization`)

This module provides a database-backed localization system for translating dynamic content that cannot be handled by static PO files, such as:

- Content Type and Content Field display names
- Permission descriptions that are not translated with PO files, and permission categories
- Any custom dynamic strings via `ILocalizationDataProvider`

## Features

- **UI Localization Overrides** (`OrchardCore.DataLocalization.UI`): Optional database overrides for UI strings discovered from embedded POT catalogs
- **Translation Editor**: Vue3-based admin UI to edit translations per culture
- **Statistics Dashboard**: Track translation progress by culture and category
- **Per-Culture Permissions**: Assign translation rights to specific cultures
- **Extensible Providers**: Add custom data sources via `ILocalizationDataProvider`

## Getting Started

1. Enable the **Data Localization** feature in the admin under **Tools → Features**
2. Navigate to **Settings → Localization → Dynamic Translations** in the admin menu
3. Select a culture from the dropdown
4. Edit translations for each category (Permissions, Content Types, etc.)
5. Use the **Statistics** page to track translation progress

## UI Localization Overrides

Enable **UI Localization Overrides** in addition to Data Localization, and open
**Settings → Localization → UI Translations**. Application and module assemblies must
be built with localization extraction enabled. The editor discovers
`{AssemblyName}.Localization.pot` resources in these assemblies and their references;
external PO files do not define the editable catalog.

Choose a configured supported culture. Browse all extracted entries, including entries
without database translations, and filter by assembly, identifier,
context, override text, or extracted comments, flags and source references. Identifiers and contexts
are case-sensitive. Entries with the same identifier in different contexts remain independent.

The UI uses the same Vue translation editor as **Dynamic Translations** (see [Translation Editor](#translation-editor)).
Assemblies form the collapsible sections and exact gettext contexts form the row groups of
their tables; source identifiers, plural identifiers, available placeholders and expandable
metadata appear beside the inputs, with one input per plural form labeled by an example count.
The counts and **Missing only** refer to database overrides, not deployed PO coverage.

Changing culture loads its translations in place. Unsaved edits prompt before they are
discarded, and a cancelled or failed culture switch retains the previous culture and edits.
Saving sends only changed UI entries, so editing a filtered subset never removes other
overrides. Edits made while a save is in flight remain unsaved until a subsequent save.

Saving an override replaces the PO translation for that culture and context.
**Restore fallback** clears all of the entry's forms and marks the removal for auto-save
or the batch **Save** button, restoring the standard PO, parent-culture (when enabled),
and source-string fallback. Existing culture fallback order is preserved: an exact-culture
PO translation still wins over a parent-culture override. UI overrides are stored separately
from dynamic data translations and do not change the `d` Liquid filter.

The feature uses the existing localization manager and localizers, so string, HTML, Razor,
DataAnnotations and Liquid `t` localization share the overrides. Overrides are **plain text**:
HTML localizers encode translation text and continue encoding format arguments. This does not
change the existing HTML behavior of trusted deployed PO translations. Composite-format
translations cannot introduce arguments absent from the extracted source.

Plural entries require all forms selected by Orchard's configured integer plural rule, in
zero-based rule order. The editor provides the culture-specific number of inputs, not the
two placeholder forms in the POT file. Partial or empty forms are rejected; remove the
entire override to restore fallback.
Orchard's plural rule takes precedence over the `Plural-Forms` header of deployed or imported
PO files, which may be outdated: e.g. French has a third form for multiples of one million,
which PO files using the older two-form rule lack. Overrides are edited, imported and selected
at runtime with Orchard's rule, while entries without an override keep the rule of their PO file.
Auto-save waits until a changed plural entry has every required form filled, or every form
cleared for removal. A manual save reports incomplete forms without losing the edits.

### Permissions and transfer

The feature reuses Data Localization permissions. `ViewDynamicTranslations` grants catalog
and export access; `ManageTranslations` grants edits/imports for all cultures, and
`ManageTranslations_{culture}` grants edits/imports for that configured culture.
Culture-specific translators without the view permission can browse and export only their
authorized cultures.
All mutation endpoints require anti-forgery tokens.

**Actions → Export overrides** downloads a UTF-8 PO file containing only the selected culture's
database overrides, preserving contexts and plural identifiers. Import targets the selected
culture and merges entries, leaving other overrides untouched. A wholly empty `msgstr`
entry removes its override. All entries are validated before any changes are stored:
unknown identifiers/contexts, mismatched plural sources, duplicate entries, fuzzy entries,
malformed fields, invalid format strings and incomplete plural translations reject the
entire import. Imports are limited to 2 MB.
**Actions → Import overrides…** opens a dialog to select the PO file.
Import uses the same editor's notifications and reloads the selected culture in place after
success; pending edits prompt before import. Export is unavailable while there are unsaved
edits or a request is in progress, so its contents always reflect saved overrides.
If the import succeeds but reloading fails, the editor becomes read-only to prevent stale
inputs from overwriting imported values. Reload the page or successfully switch culture to
resume editing.

### Storage, caching and extension points

The overrides are stored in a document using Orchard's tenant-scoped document manager, including immutable
snapshots, concurrency checks and distributed-cache versioning. The runtime pins a committed
snapshot for each shell scope and caches overlaid dictionaries by snapshot and fallback
dictionary identity. Subsequent scopes see committed updates and removals through the
document manager's normal invalidation mechanism; no application restart is required.

Use `IUITranslationsManager` to discover available identifiers and metadata, and to read,
validate, update, import and export translations from automation or other admin workflows.
It doesn't bypass catalog validation. Imports and exports use the PO format, identified by its
`po` extension; the export endpoint accepts it as its `format` parameter. The framework's
`ITranslationOverrideProvider` hook applies versioned overlays after standard providers
without modifying shared PO dictionaries or replacing core localizers. Disabling the
feature leaves the documents stored but stops applying overrides.
Custom overlays must mark untrusted values in `CultureDictionary.PlainTextTranslations`
so HTML localizers encode them.

## Admin UI

### Translation Editor

The translation editor displays all translatable strings grouped by category (or assembly
for UI translations), following the layout of the other admin lists:

- **Command bar**: A sticky bar with the live **Search** box and an **Actions** menu
  holding secondary actions: **Export overrides** and **Import overrides…** for UI
  translations, **Statistics** for dynamic translations, and **Expand all** / **Collapse all**.
- **Action bar**: The **Save** button (also <kbd>Ctrl</kbd>+<kbd>S</kbd>) and an
  unsaved-changes indicator, in the bar fixed to the bottom of the page like the other
  admin editors.
- **Filters**: The **Culture** and **Category** (or **Assembly**) selectors, the
  **Missing only** switch, the **Auto-save** switch (enabled by default, saves after
  2 seconds of inactivity), and a count of the shown, total and translated strings.

Each category is a collapsible section whose header shows its translated/total count and a
progress bar. Large catalogs initially expand only the first section; searching or filtering
expands every section with matches. The section's table lists, per row:

- The original string (key), grouped under its context when present
- An input for the translated value, or one per plural form
- A status icon (translated, missing or unsaved) and, for UI translations, **Restore fallback**

### Statistics Dashboard

The statistics dashboard shows translation completion progress:

- **Overall Progress**: Total translation progress across all cultures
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

1. Go to **Access Control → Roles**
2. Edit the desired role
3. Under **Data Localization**, check the culture-specific permission (e.g., "Manage fr-FR translations")

## Built-in Data Providers

The module includes these built-in `ILocalizationDataProvider` implementations:

### Admin Menu Provider

Provides admin menu display names for translation.

Admin menu providers, including content-type admin menu nodes, require both `OrchardCore.DataLocalization` and `OrchardCore.AdminMenu`. Content type and content field display names remain available for translation when `OrchardCore.Contents` and `OrchardCore.DataLocalization` are enabled, even if `OrchardCore.AdminMenu` is disabled.

- **Context**: `Admin Menus` or `Admin Menus:{menuName}`
- **Strings**: Display names of all admin menu / sub menu items

### Content Type Provider

Provides content type display names for translation.

- **Context**: `Content Types`
- **Strings**: Display names of all content types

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

| Feature       | `IStringLocalizer` (T) | `IDataLocalizer` (D)                      |
|---------------|------------------------|-------------------------------------------|
| Source        | PO files (static)      | Database (dynamic)                        |
| HTML encoding | Auto-encoded by Razor  | Auto-encoded by Razor                     |
| Pluralization | Supported              | Not supported                             |
| Arguments     | `T["Hello {0}", name]` | `D["Hello {0}", "Context", name]`         |
| Use case      | Static UI strings      | Dynamic data (content types, permissions) |

## Liquid filters

For more information on using data locaization filters in Liquid templates, see the [Liquid Localization filters documentation](../Liquid/README.md#localization-filters).

## Video

This video translates content type names and other site data.

<!-- video:data-localization -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/E3XMB-lN80Q" title="Dynamic Translations: Translate Type Names and Other Site Data" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
