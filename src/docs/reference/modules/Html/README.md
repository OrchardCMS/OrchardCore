---
features:
  OrchardCore.Html: Html
---

# Body

## Theming

### Shapes

The following shapes are rendered when the `HtmlBodyPart` is attached to a content type:

| Name           | Display type | Default location | Model type              |
|----------------|--------------|------------------|-------------------------|
| `HtmlBodyPart` | `Detail`     | `Content:5`      | `HtmlBodyPartViewModel` |
| `HtmlBodyPart` | `Summary`    | `Content:10`     | `HtmlBodyPartViewModel` |

### HtmlBodyPartViewModel

The following properties are available on the `HtmlBodyPartViewModel` class:

| Property           | Type                   | Description                                           |
|--------------------|------------------------|-------------------------------------------------------|
| `Body`             | `string`               | The exact authored HTML source.                        |
| `Html`             | `string`               | The HTML after shortcodes and sanitization.            |
| `ContentItem`      | `ContentItem`          | The content item of the part.                         |
| `HtmlBodyPart`     | `HtmlBodyPart`         | The `HtmlBodyPart` instance.                          |
| `TypePartSettings` | `HtmlBodyPartSettings` | The settings of the part.                             |

### HtmlBodyPart

The following properties are available on `HtmlBodyPart`:

| Name          | Type                                   | Description                                                                                                                                                          |
|---------------|----------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `Body`        | `string`                               | The exact authored HTML source. Liquid syntax is not executed. |
| `Content`     | `dynamic` | The raw content of the part. |
| `ContentItem` | `ContentItem` | The content item containing this part. |

## Sanitization

By default, rendered HTML is sanitized after shortcodes are processed. The authored source is persisted unchanged.

You can disable final-output sanitization for trusted content by unchecking the `Sanitize HTML` setting, or further configure the [HTML sanitizer](../Sanitizer/README.md).

## Editors

The __HtmlBody Part__ editor can be different for each content type. In the __HtmlBody Part__ settings of a
content type, just select the one that needs to be used.

There are three predefined editor names:

- `Default` is the editor that is used by default.
- `Wysiwyg` is the editor that provides a WYSIWYG experience.
- `Monaco` is the editor that provides a source code experience.

### Video

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/lnjdRildsL8" title="Monaco Editor - Orchard Core Demo" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

### Custom editors

Customizing the editor can mean to replace the predefined one with different experiences, or to provide
new options for the user to choose from.

To create a new custom editor, it is required to provide two shape templates, one to provide
the name of the editor (optional if you want to override an existing one), and a shape to
render the actual HTML for the editor.

#### Declaration

To declare a new editor, create a shape named `HtmlBodyPart_Option__{Name}` where `{Name}` is a value
of your choosing. This will be represented by a file named `HtmlBodyPart-{Name}.Option.cshtml`.

Sample content:

```csharp
@{
    string currentEditor = Model.Editor;
}
<option value="Wysiwyg" selected="@(currentEditor == "Wysiwyg")">@T["WYSIWYG editor"]</option>
```

#### HTML editor

To define what HTML to render when the editor is selected from the settings, a shape named `HtmlBodyPart_Edit__{Name}` corresponding to a file `HtmlBodyPart-{Name}.Edit.cshtml` can be created.

Sample content:

```csharp
@using OrchardCore.Html.ViewModels
@model HtmlBodyPartViewModel

<fieldset class="mb-3">
    <label asp-for="Body">@T["Body"]</label>
    <textarea asp-for="Body" rows="5" class="form-control"></textarea>
    <span class="hint">@T["The body of the content item."]</span>
</fieldset>
```

### Overriding the predefined editors

You can override the HTML editor for the `Default` editor by creating a shape file named  
`HtmlBodyPart.Edit.cshtml`. The WYSIWYG editor is defined by using the file named  
`HtmlBodyPart-Wysiwyg.Edit.cshtml`.

## Video {#video_1}

This video writes the body of a content item with the Html and Markdown editors.

<!-- video:html-and-markdown-editors -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/3clJc4yscS0" title="Html and Markdown: Write the Body of Your Content" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
