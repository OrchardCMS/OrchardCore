# OrchardCore.DisplayManagement

This article is about Display management and placement files.

## Placement files

Any module or theme can contain an optional `placement.json` file providing custom placement logic.

!!! note
    The `placement.json` file must be added at the root of a module or a theme.

### Format

A `placement.json` file contains an object whose properties are shape types. Each of these properties is an array of placement rules.

In the following example, we describe the placement for the `TextField` and `Parts_Contents_Publish` shapes.

```json
{
  "TextField": [ ... ],
  "Parts_Contents_Publish" : [ ... ]
}
```

A placement rule contains two sets of data:

- **Filters** - defines what specific shapes are targeted.
- **Placement information** - the placement information to apply when the filter is matched.

Currently you can filter shapes by:

- Their original type, which is the property name of the placement rule, like `TextField` or `ContentPart`.
- `displayType` (Optional): The display type, like `Summary` and `Detail` for the most common ones.
- `differentiator` (Optional): The differentiator which is used to distinguish shape types that are reused for multiple elements, like field names.

!!! note
    Shape type (placement.json property name) DOES NOT necessarily align with with your part type. For instance, if you created a Content Part `GalleryPart` without a part driver, your shape type will be `ContentPart` with differentiator `GalleryPart`. So your placement.json would look like

```json
{
  "ContentPart": [{
  "place":"SomeZone",
  "differentiator":"GalleryPart"
  }],
  "GalleryPart": [{...}] //this wont work unless you registered a driver for the part
}
```

The same distinction applies to editors. Content part editors are wrapped in a `ContentPart_Edit` shape, so hiding or moving the whole editor row in the admin UI should target `ContentPart_Edit`, not only the inner part editor shape.

For example, to hide the `Services` named part on the `LandingPage` editor:

```json
{
  "ContentPart_Edit": [{
    "place":"-",
    "differentiator":"LandingPage-Services"
  }]
}
```

If you target only an inner editor shape such as `BagPart_Edit`, the wrapper may still render unless its child shapes are also removed.

## Differentiator patterns

The differentiator to use depends on **which shape type you are targeting**, not just on the content part or field you are thinking about.

| Shape type | Typical usage | Differentiator pattern | Example |
|---|---|---|---|
| `BagPart`, `FlowPart`, `TitlePart` | Part display shape, or inner `XxxPart_Edit` shape from a part driver | `{PartName}` | `Services`, `FlowPart`, `TitlePart` |
| `ContentPart` | Display wrapper for parts without their own display driver | `{PartName}` | `GalleryPart` |
| `ContentPart_Edit` | Admin editor wrapper for a content part | `{ContentType}-{PartName}` | `PlacementTest-BagPart`, `LandingPage-Services`, `Article-TitlePart` |
| `TextField`, `HtmlField`, `ContentPickerField`, etc. | Standard field display/editor shapes | `{PartName}-{FieldName}` | `Article-Subtitle`, `Address-City` |
| `TextField_Display`, `HtmlField_Display`, etc. | Field display-mode shapes | `{PartName}-{FieldName}-{FieldType}_Display__{DisplayMode}` | `Blog-Subtitle-TextField_Display__Header` |

`PartName` is the name of the attached part. For non-named parts this is usually the part type, such as `BagPart`, `FlowPart`, `WidgetsListPart`, or `TitlePart`. For named parts, use the custom part name such as `Services`.

### Examples by shape type

#### Content part display shapes

To hide a named `Services` BagPart on the front end:

```json
{
  "BagPart": [{
    "differentiator":"Services",
    "place":"-"
  }]
}
```

To hide a `TitlePart` display shape on the front end:

```json
{
  "TitlePart": [{
    "differentiator":"TitlePart",
    "place":"-"
  }]
}
```

#### Content part editor wrappers

To hide the whole BagPart editor row on the `PlacementTest` editor:

```json
{
  "ContentPart_Edit": [{
    "differentiator":"PlacementTest-BagPart",
    "place":"-"
  }]
}
```

To hide the whole FlowPart editor row:

```json
{
  "ContentPart_Edit": [{
    "differentiator":"PlacementTest-FlowPart",
    "place":"-"
  }]
}
```

To hide the whole WidgetsListPart editor row:

```json
{
  "ContentPart_Edit": [{
    "differentiator":"PlacementTest-WidgetsListPart",
    "place":"-"
  }]
}
```

To hide the whole TitlePart editor row:

```json
{
  "ContentPart_Edit": [{
    "differentiator":"PlacementTest-TitlePart",
    "place":"-"
  }]
}
```

Use `ContentPart_Edit` when you want to move or hide the whole editor row, including its label, description, and wrapper. Shapes such as `BagPart_Edit`, `FlowPart_Edit`, or `TitlePart_Edit` only target the inner editor content.

For shapes that are built from a content item, you can filter by the following built in filter providers:

- `contentType` (Optional): A single ContentType or Stereotype, or an array of ContentTypes and / or Stereotypes that the content item from which the shape was built should match. `*` maybe used to match all content types starting with the preceding value, i.e. `Art*`.
- `contentPart` (Optional): A single ContentPart or an of array of ContentParts that the content item from which the shape was built should contain.
- `path` (Optional): A single path or an of array of paths that should match the request path. A path that ends with `*` matches all the paths starting with the preceding value, i.e. `/blog/*`.

A module can add its own filters by implementing `IPlacementNodeFilterProvider`. `CreateFilter()` is called once for each rule that has the property, and returns the filter that is called each time a shape is placed. Parse the expression in `CreateFilter()`, and don't use a scoped service in the filter, since the rules are shared by all the requests.

```csharp
// "culture": [ "fr", "fr-CA" ]
public sealed class CulturePlacementNodeFilterProvider : IPlacementNodeFilterProvider
{
    public string Key => "culture";

    public Func<ShapePlacementContext, bool> CreateFilter(object expression)
    {
        var cultures = PlacementFilterExpression.GetValues(expression);

        return context => cultures.Contains(CultureInfo.CurrentUICulture.Name);
    }
}
```

```csharp
services.AddSingleton<IPlacementNodeFilterProvider, CulturePlacementNodeFilterProvider>();
```

Placement information consists of:

- `place` (Optional): The actual location of the shape in the rendered zone. A value of `-` will hide the shape, and a value starting with `/` will move the shape to a layout zone.
- `alternates` (Optional): An array of alternate shape types to add to the current shape's metadata.
- `wrappers` (Optional): An array of shape types to use as wrappers for the current shape.
- `shape` (Optional): A substitution shape type.

#### Position format

The `place` value follows the format `Zone:Position`, where:

- **Zone** is the target zone name (e.g., `Content`, `Parts`).
- **Position** is an optional numeric value that determines the ordering of shapes within the zone.

Examples:

| Place Value      | Zone    | Position                | Description                                              |
|------------------|---------|-------------------------|----------------------------------------------------------|
| `Content`        | Content | *(empty, treated as 0)* | Places in Content zone at default position               |
| `Content:5`      | Content | 5                       | Places in Content zone at position 5                     |
| `Content:5.1`    | Content | 5.1                     | Places in Content zone at position 5.1 (between 5 and 6) |
| `Content:before` | Content | before                  | Places before all numbered positions                     |
| `Content:after`  | Content | after                   | Places after all numbered positions                      |
| `Content:start`  | Content | start                   | Places truly first, before everything (including `before`) |
| `Content:end`    | Content | end                     | Places truly last, after everything (including free text) |

##### Position ordering rules

Shapes within a zone are sorted by their position using these rules:

- Positions are compared **numerically**, not alphabetically (e.g., `2` comes before `10`).
- **Dot notation** is supported for sub-positioning: `1.1` comes after `1` but before `2`. Positions like `1.5` can be used to insert shapes between `1` and `2`.
- The special keyword **`before`** places a shape before all numbered positions (internally mapped to `-9999`).
- The special keyword **`after`** places a shape after all numbered positions (internally mapped to `9999`).
- The special keyword **`start`** places a shape truly first — before *every* other position, including `before`.
- The special keyword **`end`** places a shape truly last — after *every* other position, including non-numeric (free-text) positions.
- A shape with **no position** (empty string) is treated as position `0`.
- When multiple shapes share the **same position**, they maintain their registration order (stable sort).

The full ordering is:

```
start  <  before  <  0 (empty)  <  1  <  1.1  <  2  <  10  <  after  <  free-text  <  end
```

###### `after` vs `end`, and `before` vs `start`

`before` and `after` are anchors **within the numeric range** — they behave like a very small and a very large number. Any **non-numeric** position (for example a value produced by the admin-menu `PrefixPosition()` helper, which alphabetizes sibling items) is *not* a number, so it sorts **after `after`**. Likewise, nothing sorts before `before` in the numeric range, but `before` is still just the low end of that range.

Use the **terminal sentinels** when an item must sort truly first or truly last regardless of *any* other position, including free text:

- **`end`** always sorts after everything, including free-text positions — use it when `after` is "not last enough."
- **`start`** always sorts before everything, including `before` — use it when `before` is "not first enough."

Like `before`/`after`, the sentinels support sub-ordering: `end.50` sorts before `end.100`, and a bare `end` sorts before both (the same way bare `after` sorts before `after.50`).

!!! note
    Position ordering within a zone is determined solely by the position value. The module or project name does not affect the order of shapes within a zone.

```json
{
  "TextField": [
    {
      "displayType": "Detail",
      "differentiator": "Article-MyTextField",
      "contentType": [ "Page", "BlogPost" ],
      "contentPart": [ "HtmlBodyPart" ],
      "path": [ "/mypage" ],
      "place": "Content",
      "alternates": [ "TextField_Title" ],
      "wrappers": [ "TextField_Title" ],
      "shape": "AnotherShape"
    }
  ]
}
```

### Placement precedence

The placement info chosen for a shape is based on the following order:

1. The main startup project (This can act as a super theme)
2. Active theme (This will be the active front end theme if you're viewing the front end, or the active admin theme if you're viewing the admin)
3. Modules (Ordered by dependencies)

### Placing Fields

Fields have a custom differentiator as their shape is used in many places.  
It is built using the `Part` it's contained in, and the name of the `Field`.  
For instance, if a field named `MyField` would be added to an `Article` content type, its differentiator would be `Article-MyField`.  
If a field named `City` was added to an `Address` part then its differentiator would be `Address-City`.

For example, to place a `TextField` named `Subtitle` attached directly to the `Article` content type:

```json
{
  "TextField": [{
    "differentiator":"Article-Subtitle",
    "place":"Content:2"
  }]
}
```

For a field named `City` attached to an `Address` part:

```json
{
  "TextField": [{
    "differentiator":"Address-City",
    "place":"Content:3"
  }]
}
```

### Field Display Modes

The placement rules are stricter for non-standard display modes.

1. The shape type must include `_Display`. For example `TextField_Display`.
2. You must use the full differentiator defined as `[PartType]-[FieldName]-[FieldType]_Display__[DisplayMode]`. For a text field named `MyField` on the Content Type `Blog` the differentiator is `Blog-MyField-TextField_Display__Header`.

```json
{
  "TextField_Display": [
    {
      "place": "Content:1",
      "differentiator": "Blog-MyField-TextField_Display__Header"
    }
  ]
}
```

## Shape differentiators

You can find information about shape differentiators in the [Templates documentation](../../modules/Templates/README.md#content-field-differentiator)

## Related Articles
- [Display Management](../DisplayManagement/README.md)

## Editor shape placement

Editor shapes support grouping placement, which allows you to group editor shapes, to create a variety of content editor layouts.

### Supported groupings

- Tabs
- Cards
- Columns

Each grouping works by itself, or can be progressive, so Tabs can support Cards, and / or Columns, and Cards can support Columns.

Groupings are created by applying a modifier and a group name.

### Modifiers

- The Tabs modifier is `#`
- The Cards modifier is `%`
- The Columns modifier is `|`

Each of these modifiers support a position modifier for the group, in the format `;` and Columns support an additional modifier for the column width, of `_`.

To apply a position modifier, or column width modifier, apply the appropriate value to every group name.

Fields or Parts which do not have a grouping will fall into the default `Content` group when other fields apply a grouping.

A single card is rendered as a card too. In the admin theme, cards render as fieldsets styled as Bootstrap cards, titled by a legend with the name of the card, and the shapes of the default `Content` group render as they are. See [Admin Theme Conventions](../../themes/admin-theme.md#cards).

Display drivers declare the card of their editor shapes with the fluent API, naming it with a localization source, whose translation is its title: `.Location(l => l.Zone("Content", "1").Card(SettingsLocalizationSources.Cache, "10"))`. Card names written in placement files are translated with Data Localization. See [Translating tab and card names](#translating-tab-and-card-names).

!!! warning "Shape position vs. group position"
    The **position** (the number after `:`) controls the order of shapes **within a zone**. The **group position** (the number after `;`) controls the order of the **groups themselves** (e.g., which tab appears first). These are two different things.

    For example, in `Parts:2#Settings;1`:

    - `:2` → The shape renders at position **2** within the zone (after shapes at position 1).
    - `#Settings;1` → The **Settings tab** is ordered at group position **1** among other tabs.

    If multiple shapes share the same position value (e.g., all use `:1`), their order will depend on module registration order, which may not be predictable. Always use **distinct positions** for shapes that need a specific order within a zone.

### Examples

In the following example we place the `MediaField_Edit` shape in a tab called `Media`, and position the `Media` tab first, and the `Content` tab second.

``` json

{
    "MediaField_Edit" : [
        {
            "place" : "Parts:0#Media;0",
            "contentType": [
                "Article"
            ]
        }
    ],
    "HtmlField_Edit" : [
        {
            "place": "Parts:0#Content;1",
            "contentType": [
                "Article"
            ]
        }

    ]
}
```

In the following example we place the `MediaField_Edit` shape in a card called `Media`, and position the `Media` card first, and the `Content` card second.

``` json

{
    "MediaField_Edit" : [
        {
            "place" : "Parts:0%Media;0",
            "contentType": [
                "Article"
            ]
        }
    ],
    "HtmlField_Edit" : [
        {
            "place": "Parts:0%Content;1",
            "contentType": [
                "Article"
            ]
        }

    ]
}
```

In the following example we place the `MediaField_Edit` shape in a column called `Media`, and position the `Media` column first, and the `Content` column second.
We also specify that the `Content` column will take 9 columns, of the default 12 column grid.

``` json

{
    "MediaField_Edit" : [
        {
            "place" : "Parts:0|Media;0",
            "contentType": [
                "Article"
            ]
        }
    ],
    "HtmlField_Edit" : [
        {
            "place": "Parts:0|Content_9;1",
            "contentType": [
                "Article"
            ]
        }

    ]
}
```

!!! note
    By default the columns will break responsively at the `md` breakpoint, and a modifier will be parsed to `col-md-9`.
    If you want to change the breakpoint, you could also specify `Content_lg-9`, which is parsed to `col-lg-9`.

#### Column layout behavior

Each shape with a column modifier (`|ColumnName`) gets its own **column wrapper** inside a Bootstrap **row** (`<div class="row">`). The column name is an arbitrary label used for the CSS class — it has no special meaning (e.g., `|MyCol_4` is the same as `|Sidebar_4` — neither implies left or right positioning).

The column **width** (the number after `_`) maps to Bootstrap's 12-column grid. For example, `_4` means `col-md-4` (4/12 = 1/3 width). If the total widths exceed 12, columns wrap to the next line automatically (standard Bootstrap behavior).

The column **position** (the number after `;`) determines the order of columns within the row.

Shapes **without** a column modifier are rendered as **full-width content outside the row**. Their vertical position relative to the column row is determined by their order in the placement sequence:

- Shapes positioned **before** the first column-specified shape render above the row.
- Shapes positioned **after** the first column-specified shape render below the row.

**Example: Three equal-width columns with a full-width field below**

``` json
{
    "TextField_Edit" : [
        {
            "place" : "Parts:1%Details;1|Col_4;1",
            "differentiator": "MyPart-FieldA"
        },
        {
            "place" : "Parts:1%Details;1|Col_4;2",
            "differentiator": "MyPart-FieldB"
        },
        {
            "place" : "Parts:1%Details;1|Col_4;3",
            "differentiator": "MyPart-FieldC"
        },
        {
            "place": "Parts:2%Details;1",
            "differentiator": "MyPart-FieldD"
        }
    ]
}
```

This produces:

- A row with three columns, each 4/12 width (1/3): FieldA, FieldB, FieldC side by side.
- Below the row: FieldD rendered at full width (no column wrapper).

**Example: Two columns with different widths**

``` json
{
    "TextField_Edit" : [
        {
            "place" : "Parts:1|Sidebar_3;1",
            "differentiator": "MyPart-FieldA"
        },
        {
            "place" : "Parts:1|Main_9;2",
            "differentiator": "MyPart-FieldB"
        }
    ]
}
```

This produces a row with a 3/12 width column (FieldA) and a 9/12 width column (FieldB).

!!! note
    The column name (e.g., `Col`, `Sidebar`, `Main`) is just an identifier used for CSS targeting via the generated class `column-{name}`. You can use any name — it does not affect positioning. To put multiple fields in separate columns, give each field a column modifier; the position (`;N`) controls their order in the row.

!!! warning
    All column-specified shapes within the same grouping level (same tab/card) share a single row. If you need multiple separate column rows, place them in different cards.

### Dynamic part placement

In the following example we place a dynamic part (part without driver, i.e. created in json) `GalleryPart` in a zone called `MyGalleryZone`. When displaying that part inside Content template we would execute:

=== Content-Product.cshtml

``` cshtml
@await DisplayZoneAsync("MyGalleryZone")
```

Dynamic parts use `ContentPart` shape for detail display with differentiator of Part name, so the placement file would look like this:

``` json
{
  "ContentPart": [
    {
      "place": "MyGalleryZone",
      "differentiator": "GalleryPart"
    }
  ]
}
```

This setup would then show your template (e.g. `GalleryPart.cshtml` or `GalleryPart.Detail.cshtml`) where `DisplayAsync` was called.

If we would like to show the same part in a summary display content template (or any other that isn't `Detail` display type):

=== Content-Product.Summary.cshtml

``` cshtml
@await DisplayZoneAsync("MyGalleryZone")
```

Our placement would look like this (note the `_Summary` suffix to ContentPart name; change your suffix accordingly):

``` json
{
  "ContentPart_Summary": [
    {
      "place": "MyGalleryZone",
      "differentiator": "GalleryPart"
    }
  ]
}
```

This setup would then show your template  (e.g. `GalleryPart.cshtml` or `GalleryPart.Summary.cshtml`) where `DisplayAsync` was called.

### Translating tab and card names

A name remains the identifier of its group, so placement rules and the generated element ids are the same in every culture: only the caption of a tab or card is translated, in the current culture, when the group is rendered.

#### Names declared by drivers

A display driver names a tab or card with a `LocalizationSource`, which PO files translate. Declare the source in the `{Area}LocalizationSources` class of the module, or reuse a member of `CommonLocalizationSources`, such as `CommonLocalizationSources.General`:

```csharp
internal static class SeoLocalizationSources
{
    public static readonly LocalizationSource OpenGraph = LocalizationSource.Create("Open Graph", typeof(SeoLocalizationSources),
        note: "Card name.");
}
```

```csharp
.Location(l => l.Zone("Parts").Tab(CommonLocalizationSources.Seo, "50").Card(SeoLocalizationSources.OpenGraph, "20"))
```

The value of the source, `Open Graph`, names the card, and the card is shown with the translation of the source. The sources are listed in the translation template of their project, see [Translation templates](../Localize/README.md#translation-templates).

Drivers that contribute to the same tab or card should share its source. When the shapes of a group are placed with different sources, the source whose type name, then value, comes first in ordinal order is used, whatever the order of the shapes.

The shapes placed in no tab are grouped in the `Content` tab, which is shown with the translation of `CommonLocalizationSources.Content`.

A tab or card named with a string, such as `.Tab("Settings")` or `.Location("Content:5#Settings")`, is shown with its name, untranslated. `.Tab()` and `.Card()` don't accept a localized string, such as `S["Settings"]`: it would name the group with its translation, which changes with the culture.

#### Names supplied by data

The tab and card names of the `placement.json` files of the enabled modules and themes, of the placement rules stored by the Placements feature, and of the custom user settings tabs, are data. They are translated with [Data Localization](../DataLocalization/README.md), in the `Tabs and Cards` category, where they are listed for translation.

When such a name has a data translation, the group is shown with it, even when a driver names the same group with a source. Otherwise, the group is shown with the translation of its source, if a driver declares one, or else with its name. When the `OrchardCore.DataLocalization` feature is disabled, the names supplied by data aren't translated.

A driver that names a tab or card from data, such as from the name of a content type, marks its location with `AsDataOwned()`, and lists the names with an `ILocalizationDataProvider` under the `Tabs and Cards` context, registered when the `OrchardCore.DataLocalization` feature is enabled. A name that several providers list is shown once in the translation editor.

```csharp
.Location(l => l.Zone("Content", "10").Tab(section.DisplayName).AsDataOwned())
```

```csharp
internal sealed class ProfileTabLocalizationDataProvider : ILocalizationDataProvider
{
    private readonly ProfileService _profileService;

    public ProfileTabLocalizationDataProvider(ProfileService profileService)
    {
        _profileService = profileService;
    }

    public async Task<IEnumerable<DataLocalizedString>> GetDescriptorsAsync()
        => (await _profileService.GetSectionNamesAsync())
            .Select(name => new DataLocalizedString(TabAndCardNames.DataLocalizationContext, name, string.Empty));
}

[RequireFeatures("OrchardCore.DataLocalization")]
public sealed class DataLocalizationStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<ILocalizationDataProvider, ProfileTabLocalizationDataProvider>();
    }
}
```

## Fluent Location API

When setting placement locations in display drivers, you can use the `PlacementLocationBuilder` fluent API as an alternative to manually constructing location strings. This makes the placement intent more explicit and reduces mistakes.

The builder enforces the **nesting hierarchy** through the rendering order (**Zone → Tab → Card → Column**), using a single fluent `PlacementLocationBuilder` class where all methods return the same instance for easy chaining.

### String syntax vs. Fluent API

```csharp
// String syntax (traditional):
.Location("Parameters:5#Settings;1")

// Fluent API (equivalent):
.Location(l => l.Zone("Parameters", "5").Tab("Settings", "1"))
```

### Available methods

The builder starts with `.Zone()` and all methods return the same `PlacementLocationBuilder` instance for fluent chaining:

| Method                      | Description                                        | String equivalent |
|-----------------------------|----------------------------------------------------|-------------------|
| `.Zone("Content", "5")`     | Sets the target zone and shape position (required) | `Content:5`       |
| `.AsLayoutZone()`           | Targets a layout zone                              | `/` prefix        |
| `.Tab("Settings", "1")`     | Groups into a tab with optional group position     | `#Settings;1`     |
| `.Card("Details", "2")`     | Groups into a card with optional group position    | `%Details;2`      |
| `.Column("Left", "1", "9")` | Groups into a column with position and width       | `\|Left_9;1`      |
| `.Group("search")`          | Assigns a group identifier for filtering           | `@search`         |

!!! note
    The `.Column()` method parameters are: `name`, `position`, `width`. For example, `.Column("Left", "1", "9")` creates a column named "Left" at position 1 with width 9.

!!! note
    `.Tab()` and `.Card()` also accept a `LocalizationSource`, such as `.Tab(CommonLocalizationSources.Settings, "1")`: the group is named `Settings` in the location, and shown with the translation of the source. See [Translating tab and card names](#translating-tab-and-card-names).

Methods can be called in any order after `.Zone()`. Levels can be skipped (e.g., `.Zone().Card()` without a `.Tab()` is valid).

### Examples

Place a shape at position 5 in the Content zone:

```csharp
.Location(l => l.Zone("Content", "5"))
// Produces: "Content:5"
```

Place a shape in a tab:

```csharp
.Location(l => l.Zone("Parameters", "1").Tab("Settings", "1"))
// Produces: "Parameters:1#Settings;1"
```

Full nesting — zone → tab → card → column:

```csharp
.Location(l => l
    .Zone("Parameters", "5")
    .Tab("Settings", "1")
    .Card("Details", "2")
    .Column("Left", "3", "9"))
    // Produces: "Parameters:5#Settings;1%Details;2|Left_9;3"
```

Place a shape in a column with a width (skipping tab and card):

```csharp
.Location(l => l.Zone("Parts", "0").Column("Content", "1", "9"))
    // Produces: "Parts:0|Content_9;1"
```

Place a shape in a layout zone:

```csharp
.Location(l => l.Zone("Content", "5").AsLayoutZone())
// Produces: "/Content:5"
```

Set location per display type:

```csharp
.Location("Summary", l => l.Zone("Content", "1"))
// Produces: "Content:1" for the "Summary" display type
```

## Videos

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/h0lZMQkUApo" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/YR8QzyAEgo4" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/pGLggL_T9jc" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video decides where parts and fields appear with placement files.

<!-- video:placement-files -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/Sl51Xv2lO-E" title="Placement: Decide Where Parts and Fields Appear" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
