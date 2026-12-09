# Body (`OrchardCore.Html`)

## Theming

### Shapes

The following shapes are rendered when the `HtmlBodyPart` is attached to a content type:

| Name           | Display Type | Default Location | Model Type              |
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
| `Content`     | The raw content of the part.           |
| `ContentItem` | The content item containing this part. |

## Sanitization

By default, rendered HTML is sanitized after shortcodes are processed. The authored source is persisted unchanged.

You can disable final-output sanitization for trusted content by unchecking the `Sanitize HTML` setting, or further configure the [HTML Sanitizer](../Sanitizer/README.md).

## Editors

The __HtmlBody Part__ editor can be different for each content type. In the __HtmlBody Part__ settings of a
content type, just select the one that needs to be used.

There are three predefined editor names:

- `Default` is the editor that is used by default.
- `Wysiwyg` is the editor that provides a WYSIWYG experience.
- `Monaco` is the editor that provides a source code experience.

#### Video

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/lnjdRildsL8" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

### Custom Editors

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
<option value="Wysiwyg" selected="@(currentEditor == "Wysiwyg")">@T["Wysiwyg editor"]</option>
```

#### HTML Editor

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
`HtmlBodyPart.Edit.cshtml`. The Wysiwyg editor is defined by using the file named  
`HtmlBodyPart-Wysiwyg.Edit.cshtml`.

## Pasted images

The `Wysiwyg` and `Trumbowyg` editors can upload the images pasted from the clipboard to the Media library. The
setting is part of each editor, in the **Pasted images** card of the `HtmlBodyPart` settings of a content type, and of
the `HtmlField` settings (see [Content Fields](../ContentFields/README.md#htmlfield)). It is available when the
`OrchardCore.Media` feature is enabled, and stored in the `PasteImageSettings` of the part or the field.

| `Mode` | Label | Behavior |
|---|---|---|
| `0` (`Default`) | **Insert inline (default)** | The editor keeps Trumbowyg's own behavior: the `pasteImage` plugin inserts the images as Base64 `data:` URLs. They are saved with the HTML, and the [HTML Sanitizer](../Sanitizer/README.md) removes them from the rendered HTML. |
| `1` (`Media`) | **Upload to the Media library** | The images are uploaded to `Folder` and inserted from there. |
| `2` (`Disabled`) | **Ignore** | The images are not inserted, and the editor shows a notice. |

`Folder` is a folder of the Media library, relative to its root, `upload/pasted` by default. It is required in `Media`
mode, and can't contain `.` or `..` segments, a drive or invalid characters. Its slashes are normalized when it is
saved, and it is kept when the mode is changed. Saving the settings of an editor that has none and is left in
`Default` mode doesn't add `PasteImageSettings` to the definition.

In `Media` and `Disabled` modes:

- A paste holding image files and no text, such as a screenshot, is handled instead of the editor.
- A paste that also holds text, such as a selection copied from Word or a web page, is pasted by the editor as usual,
  without the Base64 images of `pasteImage`. The images it added are then handled: in `Disabled` mode they are all
  removed, whatever their source. In `Media` mode the images carried as `data:` URLs, as Word does, are uploaded, the
  images with a web address (`http:`, `https:` or a relative URL) are left as they are, and the others, such as
  `file:` or `blob:` images, which the site can't show, are removed with a notice. The images that were in the editor
  before the paste are never changed.
- The PNG, JPEG, GIF, WebP and BMP images are accepted. The other types, and the images larger than the
  `MaxFileSize` of the [Media options](../Media/README.md#configuration), are reported and not uploaded.

In `Media` mode:

- Each image is uploaded to `api/media/Upload?path={Folder}` with the name `pasted-{guid}.{extension}`, one at a time,
  in the order of the paste. The upload requires the permissions of any upload to that folder, and the extension must
  be allowed by the Media options. The error of the server is shown under the editor.
- The uploads are listed in the upload toast of the media fields, at the bottom of the page, with their progress and
  their errors. The title of the placeholder of each image shows its progress too.
- A placeholder holds the place of each image while it uploads, and is never saved: the textarea of the editor, which
  the code view shows and the form posts, has the content the paste replaced in its place, if any. The form can't be
  submitted while an upload is running; a script calling `form.submit()` directly isn't blocked.
- The image is inserted as an `[image]` shortcode with its path, or as an `img` element with its URL when
  **Insert Media with url** (`InsertMediaWithUrl`) is checked for the `Trumbowyg` editor. The `Wysiwyg` editor always
  inserts shortcodes, like its **Insert Media** button.
- The uploaded files stay in the Media library when the content item isn't saved.

```json
{
  "PartName": "HtmlBodyPart",
  "Name": "HtmlBodyPart",
  "Settings": {
    "ContentTypePartSettings": { "Editor": "Trumbowyg" },
    "HtmlBodyPartTrumbowygEditorSettings": { "InsertMediaWithUrl": false },
    "PasteImageSettings": { "Mode": 1, "Folder": "upload/pasted" }
  }
}
```

The editors of the content types without `PasteImageSettings` are in `Default` mode, as are all the editors when the
`OrchardCore.Media` feature is disabled. The behavior is implemented by the `mediaPasteImage` Trumbowyg plugin, which
`trumbowyg.media.tag.js` and `trumbowyg.media.url.js` register: it reads the mode, folder and insert format from the
`data-paste-image-*` attributes the Media wrapper of the editor renders, and enables `pasteImage` only in `Default`
mode.

## Video

This video writes the body of a content item with the Html and Markdown editors.

<!-- video:html-and-markdown-editors -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/3clJc4yscS0" title="Html and Markdown: Write the Body of Your Content" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
