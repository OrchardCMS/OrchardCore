# Content Fields (`OrchardCore.ContentFields`)

This module provides common content fields for capturing data in Orchard Core. Fields are typically added to a content part, which is then added to a content type. 

!!! note
    While the UI allows adding fields directly to content types, behind the scenes it creates a content part with the same name as the content type and attaches the fields to it.

Fields support multiple editors — different UIs for data input. For example, a TextField can have editors like `Email`, `TextArea`, or `Tel`. Editors can be configured in the field settings.

## Available Fields

| Name                                | Properties                                                     | Available Editors                                                                                                                  |
|-------------------------------------|----------------------------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------|
| `BooleanField`                      | `bool Value`                                                   | (Standard "empty"), `Switch`                                                                                                       |
| `ContentPickerField`                | `string[] ContentItemIds`                                      | (Standard "empty")                                                                                                                 |
| `DateField`                         | `DateTime? Value`                                              | (Standard "empty"), `Localized`                                                                                                    |
| `DateTimeField`                     | `DateTime? Value`                                              | (Standard "empty")                                                                                                                 |
| `HtmlField`                         | `string Html`                                                  | (Standard "empty"), `Monaco`, `Multiline`, `Trumbowyg`, `Wysiwyg`                                                                  |
| `LinkField`                         | `string Url, string Text`                                      | (Standard "empty")                                                                                                                 |
| `LiquidField`                       | `string Liquid`                                                | (Standard "empty")                                                                                                                 |
| `LocalizationSetContentPickerField` | `string[] LocalizationSets`                                    | (Standard "empty")                                                                                                                 |
| `MarkdownField`                     | `string Markdown`                                              | (Standard "empty"), `Wysiwyg`                                                                                                      |
| `MediaField`                        | `string[] Paths`                                               | (Standard "empty"), `Attached`                                                                                                     |
| `MultiTextField`                    | `string[] Values`                                              | (Standard "empty"), `CheckboxList`, `Picker`                                                                                       |
| `NumericField`                      | `decimal? Value`                                               | (Standard "empty"), `Range`, `Select`, `Slider`, `Spinner`                                                                         |
| `GeoPointField`                     | `decimal Latitude, decimal Longitude`                          | (Standard "empty"), `Leaflet`                                                                                                      |
| `TaxonomyField`                     | `string TaxonomyContentItemId, string[] TaxonomyContentItemId` | (Standard "empty"), `Tags`                                                                                                         |
| `TextField`                         | `string Text`                                                  | (Standard "empty"), `CodeMirror`, `Color`, `Email`, `Header`, `IconPicker`, `Monaco`, `PredefinedList`, `Tel` , `TextArea` , `Url` |
| `TimeField`                         | `TimeSpan? Value`                                              | (Standard "empty")                                                                                                                 |
| `UserPickerField`                   | `string[] UserIds`                                             | (Standard "empty"), `UserNames`                                                                                                    |
| `YoutubeField`                      | `string EmbeddedAddress, string RawAddress`                    | (Standard "empty")                                                                                                                 |

!!! note
    Each field is rendered by a corresponding `Shape Type` that uses its own Display view model.  
    Example: `BooleanField` uses shape type `BooleanField` with `DisplayBooleanFieldViewModel`.

## Editors and Display Modes

Fields support different editors for input and display modes for output:

- **Editors**: Control how data is entered (e.g., WYSIWYG for HTML, DatePicker for dates)
- **Display Modes**: Control how data is rendered (e.g., different formatting for dates)

You can create custom editors and display modes by following the patterns in the "Creating Custom Fields" section.

!!! note
    The `MediaField`'s `Attached` editor is documented in the [Media module](../Media/README.md). It stores files under `mediafields/` and requires the `ManageAttachedMediaFieldsFolder` permission.

## Usage

From a `Content` template, you can reference a field's value like this
(if the content type is `Article` and has a Text Field named `MyField`):

=== "Liquid"

    ``` liquid
    {{ Model.ContentItem.Content.Article.MyField.Text }}
    ```

=== "Razor"

    ``` html
    var fieldValue = Model.ContentItem.Content.Article.MyField.Text;
    ```

From a field shape (see Shape Type in the table listing all the fields) you can also access properties specific to each view model.

### Default field templates

The default template of each field renders the display name of the field next to its value, localized with the `Content Fields:{PartName}` context of the data localizer:

- On the front end, the `{FieldType}.cshtml` template, e.g. `TextField.cshtml`, renders the name in a `<span class="name">` element and the value in a `value` element:

    ``` html
    <div class="field field-type-textfield field-name-lead-rating">
        <span class="name">Rating</span>
        <span class="value">Hot</span>
    </div>
    ```

- In the admin, the `{FieldType}.DetailAdmin.cshtml` template, e.g. `TextField.DetailAdmin.cshtml`, renders the field as a row of the admin theme, with the name in an `ocat-label` element and the value in an `ocat-end` element. A field is rendered in the `DetailAdmin` display type when a placement places it there. The display modes have their own `DetailAdmin` template, named after their alternate, e.g. `TextField-Header.Display.DetailAdmin.cshtml`, which renders the value in the same row.

On the front end, the `TaxonomyField-Tags` and `UserPickerField-UserNames` display modes render the name too, and the `TextField-Header` display mode renders the value alone, as a heading.

To render a value without its name, override the template of the field in your theme, for a single field with an alternate such as `{PartType}-{FieldName}.cshtml`, e.g. `RawHtml-Content.liquid` in **TheBlogTheme**.

### Common field properties

The convention for a field view model is to also expose these properties:

| Property              | Description                                                                                          |
|-----------------------|------------------------------------------------------------------------------------------------------|
| `Field`               | The ContentField.                                                                                    |
| `Part`                | The ContentPart that contains the field.                                                             |
| `PartFieldDefinition` | The Content Part Field Definition that contains the part. Which also give access to the Content Type |

Some view models have special properties that are computed from the actual field data and which are more useful for templating.

### `HtmlField`

#### `DisplayHtmlFieldViewModel`

| Property | Description                                                   |
|----------|---------------------------------------------------------------|
| `Html`   | The rendered HTML after shortcodes and optional sanitization.  |

#### Html Field Example

``` liquid
{{ Model.Html }}
```

or, to display the exact authored source:

``` liquid
{{ Model.Field.Html }}
```

Liquid syntax in `HtmlField` is not executed. Use `LiquidField` when templating is required.

### `DateTimeField`

#### `DisplayDateTimeFieldViewModel`

| Property        | Description                                 |
|-----------------|---------------------------------------------|
| `LocalDateTime` | The date time in the time zone of the site. |

#### DateTime Field Example

``` liquid
{{ Model.LocalDateTime }}
```

or, to display the UTC value before it is converted:

``` liquid
{{ Model.Value }}
```

### `ContentPickerField`

#### Settings

| Setting                  | Description                                                                                                                                    |
|--------------------------|------------------------------------------------------------------------------------------------------------------------------------------------|
| `Required`               | Whether to ensure at least one element is selected.                                                                                            |
| `Multiple`               | Whether to allow multiple elements to be selected.                                                                                             |
| `DisplayAllContentTypes` | When enabled, all content types can be selected.                                                                                               |
| `DisplayedContentTypes`  | The content types that can be selected. Used when `DisplayAllContentTypes` is `false`.                                                         |
| `DisplayedStereotypes`   | Restricts the selectable content types to those matching one of the given stereotypes. Takes precedence over `DisplayedContentTypes` when set. |
| `Placeholder`            | The placeholder text to display in the picker input on the editor.                                                                             |
| `Hint`                   | The hint text to display below the field on the editor.                                                                                        |
| `TitlePattern`           | A Liquid pattern used to render the title of each item in the picker. Defaults to `{{ Model.ContentItem \| display_text }}`.                   |

#### Multi-select content picker

A `ContentPickerField` accepts at most one ID by default, even though its value
is a `ContentItemIds` array. Set `Multiple` to `true` on the **field definition**
before assigning a roster, calendar, or other collection of related items.
Set `DisplayedContentTypes` to the technical type names editors should be able
to select. This filters editor choices; it is not a server-side type validation
or authorization rule. Alternatively, use `DisplayAllContentTypes: true` to
show all types without a stereotype. Nonempty `DisplayedStereotypes` takes
precedence over `DisplayedContentTypes`.

Assume a `Team` content type has a `Team` part and `Person` is an existing
content type. Save this as `roster-field.json`:

```json
{
  "name": "Roster",
  "fieldName": "ContentPickerField",
  "settings": {
    "ContentPartFieldSettings": {
      "displayName": "Team roster"
    },
    "ContentPickerFieldSettings": {
      "Multiple": true,
      "Required": false,
      "DisplayAllContentTypes": false,
      "DisplayedContentTypes": ["Person"]
    }
  }
}
```

`name` identifies this field; `fieldName` identifies its registered field type.
Keep the contributed settings container and its members Pascal-cased as shown.
These JSON properties are not generated CLI options such as `--multiple`.

```bash
pomi content settings show ContentPickerFieldSettings
pomi content fields create Team --body-file roster-field.json
pomi content fields show Team Roster --output json
pomi content items schema Team
```

For an existing field, read its definition first, preserve its other settings,
merge the picker settings above, and save the complete definition to the file.
Use `pomi content fields update Team Roster --body-file roster-field.json`
instead of `create`. Definition updates replace the supplied definition; do
not overwrite an existing field with an incomplete example.

Save a content payload as `team.json`, replacing the example IDs with actual
`Person` content item IDs (not version IDs):

```json
{
  "ContentType": "Team",
  "Team": {
    "Roster": {
      "ContentItemIds": ["PERSON_ITEM_ID_1", "PERSON_ITEM_ID_2"]
    }
  }
}
```

Include any other fields required by your `Team` definition, then validate
before creating content:

```bash
pomi content items validate --body-file team.json
```

For a calendar field, use a different field name such as `Calendar` and
`DisplayedContentTypes: ["Event"]`, with IDs of existing `Event` items. Each
picker field needs its own `Multiple: true` setting. `Required: true` additionally
requires at least one ID; otherwise an empty array is allowed.

`content settings list` lists contracts registered by enabled modules, not every
setting the server accepts. Content Fields contributes `ContentPickerFieldSettings`;
older servers or other fields may have no registered contract. If it is missing,
check `pomi content field-types list --take 200` and the field's module documentation,
then read the stored definition and validate a representative multi-item payload.
Do not conclude that an absent contract means its settings are unsupported.

#### Displaying Localized Content Items

When the content type uses `LocalizationPart`, you can display the culture code alongside the display text in the picker by setting the `TitlePattern` to:

```liquid
{{ Model.ContentItem | display_text }} ({{ Model.ContentItem.Content.LocalizationPart.Culture }})
```

This renders the display text of the content item followed by its culture code in parentheses, for example `My Article (en)`.

#### ContentPicker Field Example

=== "Liquid"

    ``` liquid
    {% assign contentItems = Model.ContentItemIds | content_item_id %}
    {% for contentItem in contentItems %}
        {{ contentItem.DisplayText }}
    {% endfor %}
    ```

=== "Razor"

    ```html
    @foreach (var contentItem in await Orchard.GetContentItemsByIdAsync(Model.ContentItemIds))
    {
        @contentItem.DisplayText
    }
    ```

Or to render the referenced content item:

=== "Liquid"

    ``` liquid
    {% assign contentItems = Model.ContentItemIds | content_item_id %}
    {% for contentItem in contentItems %}
        {{ contentItem | shape_build_display: "Detail" | shape_render }}
    {% endfor %}
    ```

=== "Razor"

    ``` html
    @foreach (var contentItem in await Orchard.GetContentItemsByIdAsync(Model.ContentItemIds))
    {
        @await Orchard.DisplayAsync(contentItem, "Detail")
    }
    ```
### `LinkField`

Field used to display a link.

#### `LinkFieldViewModel`

| Property | Description                                                                                                           |
|----------|-----------------------------------------------------------------------------------------------------------------------|
| Url      | A valid URI for the href                                                                                              |
| Text     | The text to display                                                                                                   |
| Target   | The target attribute for the anchor tag, [Target](https://developer.mozilla.org/en-US/docs/Web/HTML/Element/a#target) |

!!! Note: By default the http and https are the only URIs permitted. In order to use other URIs like mailto and tel you must configure the [HTML Sanitizer](../Sanitizer/README.md). 

#### Link Field Example 

=== "Liquid"

``` liquid
<a href='{{Model.Url}}' Target={{Model.Target}}>{{Model.Text}}</a>
```

=== "Razor"

```html
<a href="@Model.Url" target="@Model.Target">@Model.Text</a>
```

### `LocalizationSetContentPickerField`

This field allows you to store the `LocalizationSet` of a `ContentItem`, when a reference shouldn't point to a specific culture of a content item.  
This simplifies getting a content item of the correct culture on the frontend.

The following example uses the `localization_set` liquid filter which returns a single ContentItem
per set based on the request culture, if no culture is specified.

#### LocalizationSet ContentPicker Field Example

=== "Liquid"

    ```liquid
    {% assign contentItems = Model.LocalizationSets | localization_set %}
    {% for contentItem in contentItems %}
        {{ contentItem.DisplayText }}
    {% endfor %}
    ```

=== "Razor"

    ``` html
    @model OrchardCore.ContentFields.ViewModels.DisplayLocalizationSetContentPickerFieldViewModel
    @using Microsoft.AspNetCore.Localization

    @inject OrchardCore.ContentLocalization.IContentLocalizationManager ContentLocalizationManager;

    @{
        var currentCulture = Context.Features.Get<IRequestCultureFeature>().RequestCulture.Culture.Name;
        var contentItems = await ContentLocalizationManager.GetItemsForSetsAsync(Model.LocalizationSets, currentCulture);
    }
    foreach (var contentItem in contentItems)
    {
        <span class="value">@contentItem.DisplayText</span>
        if (contentItem != contentItems.Last())
        {
            <span>,</span>
        }
    }
    ```

### `UserPickerField`

The User Picker field allows you to relate users to a content item.

When adding the field to a content type, use the settings to specify whether to

- List all users,
- List users from specific roles.

#### UserPicker Field Example

=== "Liquid"

    ```liquid
    {% assign users = Model.UserIds | users_by_id %}
    {% for user in users %}
        {{ user.UserName }} - {{ user.Email }}
    {% endfor %}
    ```

=== "Razor"

    ``` html
    @model OrchardCore.ContentFields.ViewModels.DisplayUserPickerFieldViewModel
    @using OrchardCore.Mvc.Utilities

    @{
        var name = (Model.PartFieldDefinition.PartDefinition.Name + "-" + Model.PartFieldDefinition.Name).HtmlClassify();
        var users = await @Orchard.GetUsersByIdsAsync(Model.UserIds);
    }

    <div class="field field-type-userpickerfield field-name-@name">
        <span class="name">@Model.PartFieldDefinition.DisplayName()</span>
        @if (users.Any())
        {
            foreach (var user in users)
            {
                <span class="value">@user.UserName</span>
                if (user != users.Last())
                {
                    <span>,</span>
                }
            }
        }
        else
        {
            <span class="value">@T["No users."]</span>
        }
    </div>

    ```

#### Video

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/vqXwK69vtMw" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

### `MultiText Field`

#### Video

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/WfP_rXz1id0" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

## Creating Custom Fields

### What to extend

Before creating a new field, the solution might be to provide a custom editor and formatter instead.

A field should represent some specific physical data and logical data. The same field can be customized
to be edited and rendered differently using both Editors and Formatters. Editors are shapes that can
be used to edit a field differently, for instance the WYSIWYG HTML editor is a custom editor for the HTML
field. Formatters are alternate shapes that can be used to render a field on the front end, for instance
a `Link` field could be rendered as a Youtube video player.

### Model Class

Create a class inheriting from `ContentField` that will represent the state of your field.
Its content will be serialized as part of the content item.
Json.NET classes can be used to customize the serialization.

Example:

```csharp
public class TextField : ContentField
{
    public string Text { get; set; }
}
```

This class needs to be registered in the DI like this:

```csharp
services.AddContentField<TextField>();
```

### Display Driver

The display driver is the component that drives how the field is displayed on the front end, edited on
the admin, updated and validated.

Create a class inheriting from `ContentFieldDisplayDriver<TextField>` and implement the three methods
`Display`, `Edit` and `DisplayAsync` by looking at examples from this module.

This class needs to be registered in the DI like this:

```csharp
services.AddContentField<TextField>()
    .UseDisplayDriver<TextFieldDisplayDriver>();
```

This will register the display driver for use with all display modes and editors.

## Creating Custom Display Modes

For each field, the convention is to create an alternate that can target different display modes. To provide
a new choice in the list of available editors for a field, create a new shape template that matches this
TextField-Header.DisplayOption
template: `{FIELDTYPE}_DisplayOption__{DISPLAYMODE}`
This shape type will match a template file named `{FIELDTYPE}-{DISPLAYMODE}.DisplayOption.cshtml`

This template will need to render an `<option>` tag. Here is an example for a Header display mode options on the Text Field:

``` html
@{
    string currentDisplayMode = Model.DisplayMode;
}
<option value="Header" selected="@(currentDisplayMode == "Header")">@T["Header"]</option>
```

Then, you can create the display mode shape by adding a file named `{FIELDTYPE}_Display__{DISPLAYMODE}` which is
represented by a template file named `{FIELDTYPE}-{DISPLAYMODE}.Display.cshtml`.

For instance, the filename for the Header Display Mode on the Text Field is named `TextField-Header.Display.cshtml`.

## Creating Custom Editors

For each field, the convention is to create an alternate that can target different editors. To provide
a new choice in the list of available editors for a field, create a new shape template that matches this
template: `{FIELDTYPE}_Option__{EDITORNAME}`
This shape type will match a template file named `{FIELDTYPE}-{EDITORNAME}.Option.cshtml`

This template will need to render an `<option>` tag. Here is an example for a Wysiwyg options on the Html Field:

``` html
@{
    string currentEditor = Model.Editor;
}
<option value="Wysiwyg" selected="@(currentEditor == "Wysiwyg")">@T["WYSIWYG editor"]</option>
```

Then you can create the editor shape by adding a file named `{FIELDTYPE}_Edit__{EDITORNAME}` which is
represented by a template file named `{FIELDTYPE}-{EDITORNAME}.Edit.cshtml`.

For instance the filename for the WYSIWYG editor on the Html Field is named `HtmlField-Wysiwyg.Edit.cshtml`.

### Customising Display Driver Registration

For both Display Modes and Editors you can customise the Display Driver that will be resolved for the particular mode.

This allows you to create custom display drivers that might return a different ViewModel to the standard Display Driver.

The resolver runs every driver whose predicate matches the selected display mode; it does not select only the most
specific match. Re-registering an existing driver with `ForDisplayMode` replaces that driver's display-mode predicate.

When adding a custom display-mode driver, you must restrict the original driver to the default display mode with
`string.IsNullOrEmpty(d)` and register each custom driver for its own named mode. Do not use an exclusion list such as
`d => d != "MyCustomDisplayMode"` for the original driver: it would also match modes added by other modules, causing
multiple drivers to run. Default-only registration lets independent modules add modes without knowing about each other.

Alter the registration for an existing Field Type or Driver Type in your module's `Startup.cs`:

```csharp
services.AddContentField<TextField>()
    .ForDisplayMode<TextFieldDisplayDriver>(d => string.IsNullOrEmpty(d))
    .ForDisplayMode<MyCustomTextFieldDisplayDriver>(
        d => string.Equals(d, "MyCustomDisplayMode", StringComparison.OrdinalIgnoreCase));
```

This example will alter the registration for the `TextFieldDisplayDriver` to resolve for only the Standard (null or empty)
display mode, and register `MyCustomTextFieldDisplayDriver` to resolve for only the custom display mode.

For example, the built-in `TaxonomyFieldDisplayDriver` matches every mode except `Tags`. A module adding a `Links`
display-mode driver must narrow that registration to the default mode:

```csharp
services.AddContentField<TaxonomyField>()
    .ForDisplayMode<TaxonomyFieldDisplayDriver>(d => string.IsNullOrEmpty(d))
    .ForDisplayMode<LinksTaxonomyFieldDisplayDriver>(
        d => string.Equals(d, "Links", StringComparison.OrdinalIgnoreCase));
```

The existing `TaxonomyFieldTagsDisplayDriver` registration still handles `Tags`. Other modules can register drivers for
their own named modes without changing this predicate or maintaining a shared exclusion list.

Editor registration is separate from display-mode registration:

```csharp
services.AddContentField<TextField>()
    .ForEditor<TextFieldDisplayDriver>(d => d != "MyCustomEditor")
    .ForEditor<MyCustomTextFieldDisplayDriver>(d => d == "MyCustomEditor");
```

This example will alter the registration for the `TextFieldDisplayDriver` to resolve for all editors except the custom editor,
and register `MyCustomTextFieldDisplayDriver` to resolve for only the custom editor.

!!! note
    When an existing driver also matches your custom display mode or editor, you must alter its registration.
    Your module must declare a dependency in `Manifest.cs` on the feature that provides the field
    (`OrchardCore.Taxonomies` in the Taxonomy example). This makes your module's `Startup.cs` run after the provider's
    startup and allows your registration to override the original predicate.

## Recipes

Example recipe snippet for creating fields:

```json
{
  "steps": [
    {
      "name": "ContentDefinition",
      "ContentTypes": [
        {
          "Name": "Person",
          "DisplayName": "Person",
          "Settings": {
            "ContentTypeSettings": {
              "Creatable": true,
              "Listable": true,
              "Draftable": true,
              "Versionable": true,
              "Securable": true
            },
            "FullTextAspectSettings": {
              "IncludeFullTextTemplate": false,
              "IncludeBodyAspect": true,
              "IncludeDisplayText": true
            }
          },
          "ContentTypePartDefinitionRecords": [
            {
              "PartName": "Person",
              "Name": "Person",
              "Settings": {}
            },
            {
              "PartName": "BiographyPart",
              "Name": "BiographyPart",
              "Settings": {
                "ContentTypePartSettings": {
                  "Position": "1"
                }
              }
            },
            {
              "PartName": "FriendsPart",
              "Name": "FriendsPart",
              "Settings": {
                "ContentTypePartSettings": {
                  "Position": "2"
                }
              }
            },
            {
              "PartName": "PersonPart",
              "Name": "PersonPart",
              "Settings": {
                "ContentTypePartSettings": {
                  "Position": "0"
                }
              }
            },
            {
              "PartName": "ArticlesPart",
              "Name": "ArticlesPart",
              "Settings": {
                "ContentTypePartSettings": {
                  "Position": "3"
                }
              }
            },
            {
              "PartName": "FamilyInfo",
              "Name": "FamilyInfo",
              "Settings": {}
            }
          ]
        }
      ],
      "ContentParts": [
        {
          "Name": "PersonPart",
          "Settings": {
            "ContentPartSettings": {
              "Attachable": true,
              "Reusable": false
            }
          },
          "ContentPartFieldDefinitionRecords": [
            {
              "FieldName": "TextField",
              "Name": "FirstName",
              "Settings": {
                "ContentPartFieldSettings": {
                  "DisplayName": "First Name"
                }
              }
            },
            {
              "FieldName": "TextField",
              "Name": "LastName",
              "Settings": {
                "ContentPartFieldSettings": {
                  "DisplayName": "Last Name"
                },
                "AzureAISearchContentIndexSettings": {
                  "Included": false
                },
                "TextFieldSettings": {
                  "Required": true
                }
              }
            },
            {
              "FieldName": "DateField",
              "Name": "DateOfBirth",
              "Settings": {
                "ContentPartFieldSettings": {
                  "DisplayName": "Date of Birth"
                }
              }
            },
            {
              "FieldName": "TextField",
              "Name": "Phone",
              "Settings": {
                "ContentPartFieldSettings": {
                  "DisplayName": "Phone",
                  "Editor": "Tel"
                },
                "TextFieldSettings": {
                  "Required": false
                },
                "AzureAISearchContentIndexSettings": {
                  "Included": false
                }
              }
            }
          ]
        },
        {
          "Name": "BiographyPart",
          "Settings": {
            "ContentPartSettings": {
              "Attachable": true,
              "Reusable": false
            }
          },
          "ContentPartFieldDefinitionRecords": [
            {
              "FieldName": "TextField",
              "Name": "Biography",
              "Settings": {
                "ContentPartFieldSettings": {
                  "DisplayName": "Biography",
                  "Editor": "TextArea",
                  "Position": "0"
                },
                "AzureAISearchContentIndexSettings": {
                  "Included": false
                },
                "TextFieldSettings": {
                  "Required": false
                }
              }
            },
            {
              "FieldName": "LinkField",
              "Name": "LinkedInProfile",
              "Settings": {
                "ContentPartFieldSettings": {
                  "DisplayName": "LinkedIn Profile"
                }
              }
            },
            {
              "FieldName": "LinkField",
              "Name": "GithubProfile",
              "Settings": {
                "ContentPartFieldSettings": {
                  "DisplayName": "Github Profile"
                }
              }
            },
            {
              "FieldName": "TextField",
              "Name": "Email",
              "Settings": {
                "ContentPartFieldSettings": {
                  "DisplayName": "Email",
                  "Editor": "Email"
                },
                "AzureAISearchContentIndexSettings": {
                  "Included": false
                },
                "TextFieldSettings": {
                  "Required": false
                }
              }
            },
            {
              "FieldName": "MultiTextField",
              "Name": "FavoriteSports",
              "Settings": {
                "ContentPartFieldSettings": {
                  "DisplayName": "Favorite Sports",
                  "Editor": "CheckboxList"
                },
                "MultiTextFieldSettings": {
                  "Required": false,
                  "Options": [
                    {
                      "name": "Soccer",
                      "value": "soccer",
                      "default": false
                    },
                    {
                      "name": "Basketball",
                      "value": "basketball",
                      "default": false
                    },
                    {
                      "name": "Hockey",
                      "value": "hockey",
                      "default": false
                    }
                  ]
                },
                "AzureAISearchContentIndexSettings": {
                  "Included": false
                }
              }
            },
            {
              "FieldName": "TextField",
              "Name": "FavoriteColor",
              "Settings": {
                "ContentPartFieldSettings": {
                  "DisplayName": "Favorite Color",
                  "Editor": "Color"
                },
                "TextFieldSettings": {
                  "Required": false
                },
                "AzureAISearchContentIndexSettings": {
                  "Included": false
                },
                "TextFieldPredefinedListEditorSettings": {
                  "Options": [
                    {
                      "name": "Soccer",
                      "value": "Soccer"
                    },
                    {
                      "name": "Basketball",
                      "value": "Basketball"
                    },
                    {
                      "name": "Hockey",
                      "value": "Hockey"
                    },
                    {
                      "name": "Football",
                      "value": "Football"
                    }
                  ],
                  "Editor": 1
                }
              }
            },
            {
              "FieldName": "TextField",
              "Name": "Website",
              "Settings": {
                "ContentPartFieldSettings": {
                  "DisplayName": "Website",
                  "Editor": "Url"
                },
                "TextFieldSettings": {
                  "Required": false
                },
                "AzureAISearchContentIndexSettings": {
                  "Included": false
                }
              }
            }
          ]
        },
        {
          "Name": "FriendsPart",
          "Settings": {
            "ContentPartSettings": {
              "Attachable": true,
              "Reusable": false
            }
          },
          "ContentPartFieldDefinitionRecords": [
            {
              "FieldName": "UserPickerField",
              "Name": "Friends",
              "Settings": {
                "ContentPartFieldSettings": {
                  "DisplayName": "Friends"
                }
              }
            }
          ]
        },
        {
          "Name": "ArticlesPart",
          "Settings": {
            "ContentPartSettings": {
              "Attachable": true,
              "Reusable": false
            }
          },
          "ContentPartFieldDefinitionRecords": [
            {
              "FieldName": "ContentPickerField",
              "Name": "FavoriteArticles",
              "Settings": {
                "ContentPartFieldSettings": {
                  "DisplayName": "Favorite Articles"
                },
                "ContentPickerFieldSettings": {
                  "Required": true,
                  "Multiple": true,
                  "DisplayAllContentTypes": false,
                  "DisplayedContentTypes": [
                    "Article"
                  ],
                  "DisplayedStereotypes": [],
                  "TitlePattern": "{{ Model.ContentItem | display_text }}"
                },
                "AzureAISearchContentIndexSettings": {
                  "Included": false
                }
              }
            }
          ]
        },
        {
          "Name": "FamilyInfo",
          "Settings": {
            "ContentPartSettings": {
              "Attachable": true,
              "Reusable": false
            }
          },
          "ContentPartFieldDefinitionRecords": [
            {
              "FieldName": "NumericField",
              "Name": "NumberOfDependents",
              "Settings": {
                "ContentPartFieldSettings": {
                  "DisplayName": "Number of dependents",
                  "Editor": "Slider"
                },
                "NumericFieldSettings": {
                  "Required": false,
                  "Scale": 0,
                  "Minimum": 0,
                  "Maximum": 10,
                  "DefaultValue": "0"
                },
                "AzureAISearchContentIndexSettings": {
                  "Included": false
                }
              }
            }
          ]
        }
      ]
    }
  ]
}
```

## Videos

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/NDUjn5_KdEM" title="YouTube video player" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/bayT58i7DVY" title="YouTube video player" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share" allowfullscreen></iframe>

This video covers the text, number, date and yes-or-no fields.

<!-- video:content-fields-overview -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/mC1uIlK9bQs" title="Content Fields: Text, Numbers, Dates and Yes or No" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video covers the link, rich text, Markdown and YouTube fields.

<!-- video:content-fields-links-html-youtube -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/t495H9BAZVA" title="Content Fields: Links, Rich Text, Markdown and YouTube Videos" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video shows how field editors and display modes give one field many faces.

<!-- video:content-fields-editors -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/zujP0UIdETM" title="Field Editors and Display Modes: One Field, Many Faces" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video relates content items to each other and to users with the Content Picker and User Picker fields.

<!-- video:content-picker-fields -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/6a2SSz2Ky60" title="Content Picker and User Picker Fields: Relate Content Items" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video writes a content field with its editor and settings.

<!-- video:content-field-create -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/iC5NxHSDZdE" title="Write a Content Field With Its Editor and Settings" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
