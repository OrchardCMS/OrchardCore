---
packages:
  - OrchardCore.DisplayManagement
aliases: ../core/DisplayManagement/
---

# Display management

## Shapes

### What is a shape?

Please review the following videos to enhance your understanding of shapes:

- [Understanding Shapes](https://youtu.be/gKLjtCIs4GU)
- [Demystifying Shapes](https://www.youtube.com/watch?v=yaZhKuD2qoI)

These videos will provide valuable insights and a clear explanation of various shapes and their properties.

### Rendering a shape

You can use the `<shape>` tag helper to render any shape, even pass properties.

:::code-group

```razor title="Razor"
@{
    var intValue = 1;
    var stringValue = "a";
}

@await DisplayAsync(await New.MyShape(Foo: 1, Bar: "a"))

<shape type="MyShape" foo="1" bar="a" />

<shape type="MyShape" prop-foo="1" bar="a" />

<shape type="MyShape" prop-foo="@intValue" prop-bar="@stringValue" />
```

```liquid title="Liquid"
{% assign customShape = "MyShape" | shape_new %}
{% shape_add_properties customShape my_string: "String Test 3", my_int: 1 %}
{{ customShape | shape_render }}

{% "MyShape" | shape_new | shape_properties: my_int: 3, my_string: "String Test 3" | shape_render %}
```

:::

For rendering content items, you could also use the following tag helper.
Note: you need to add `@addTagHelper *, OrchardCore.Contents.TagHelpers` to your `_ViewImports.cshtml` file to load this tag helper. Ensure your project file also has a reference to OrchardCore.Contents.TagHelpers.

:::code-group

```razor title="Razor"
<contentitem alias="alias:main-menu" display-type="Detail" />
```

```liquid title="Liquid"
{% contentitem alias: "alias:main-menu", display_type: "Detail" %}
```

:::

#### Linking to a content item

Use the `display-for` attribute on an anchor to link to the display page of a content item. If the content item has a preview URL, for example from `PreviewPart`, the link uses that URL instead.

In Razor, add the tag helpers to your `_ViewImports.cshtml` file:

```razor
@addTagHelper *, OrchardCore.Contents.TagHelpers
```

The project file must also have a direct reference to `OrchardCore.Contents.TagHelpers`.

:::code-group

```razor title="Razor"
<a display-for="@Model.ContentItem">View content</a>
```

```liquid title="Liquid"
{% a display_for: Model.ContentItem %}View content{% enda %}
```

:::

The `edit-for`, `admin-for`, `remove-for` and `create-for` attributes (`edit_for`, `admin_for`, `remove_for` and `create_for` in Liquid) link to the matching admin pages of the content item.

#### Manipulating shape metadata

It's possible to manipulate a shape's metadata by using the `metadata` tag helper as a child of the shape's tag helper. The metadata tag helper allows you to:

- Change the display type
- Add, remove, or clear alternates
- Add, remove, or clear wrappers

Metadata tag helper example:

```xml
<menu alias="alias:main-menu">
    <metadata display-type="summary">
        <clear-alternates />
        <add-alternate name="Menu_Alternate1" />
        <add-alternate name="Menu_Alternate2" />
        <remove-alternate name="Menu_Alternate1" />
        <clear-wrappers />
        <add-wrapper name="Menu_Wrapper1" />
        <add-wrapper name="Menu_Wrapper2" />
        <remove-wrapper name="Menu_Wrapper2" />
    </metadata>
</menu>
```

#### Adding properties with additional tag helpers

Properties can be passed to a shape by adding attributes to the shape tag helper, as mentioned above. But you can also use the `<add-property>` tag helper inside `<shape>`. This even lets you pass Razor code as properties with the `IHtmlContent` value, if you omit the `value` attribute. Something that can't be easily done otherwise.

```xml
<shape type="MyShape">
    <add-property name="foo" value="1" />
    <add-property name="bar" value="a" />
    <add-property name="content">
        <h2>Some complicated HTML</h2>
        <div>
            You can even include shapes:
            <shape type="AnotherShape" prop-count="10" />
        </div>
    </add-property>
</shape>
```

This is the same as `<shape type="MyShape" prop-foo="1" prop-bar="a" prop-content="@someHtmlContentVariable" />` where you'd have to construct `someHtmlContentVariable` separately. Of course, you can mix and match the different formats, for example, to only use `<add-property>` when you want to pass HTML content as property.

### Layout recovery during error handling

If adding the view body or rendering the zones or the layout fails in `ThemeLayout`, the layout's zones and cached output are cleared and the original exception is rethrown. An error handler can then render with the same layout without reusing the failed body, partially rendered zones, or widgets. The layout shape, its metadata and alternates, and its non-shape properties are kept, while every `IShape`-valued property is treated as a zone and removed. Other scoped services, such as the page title builder, keep their state.

Failures before `ThemeLayout` starts, failures while writing the rendered output, and successful request re-executions don't reset the layout. Only layouts deriving from `ZoneHolding`, such as the default `Layout` shape, are reset.

### Shape debug information

You can instruct Orchard Core to write HTML comments around rendered shapes. This makes it easier to determine which Razor or Liquid template produced a specific fragment in the final page output.

Enable it per site from **Settings → Debugging** by checking **Write shape debug information**. The setting is disabled by default.

When enabled, rendered shapes are wrapped with comments similar to the following:

```html
<!--shape-start type:Menu bindings:Menu__Main => Themes/Contoso/Views/Menu-Main.cshtml (razor) -->
...
<!--shape-end type:Menu-->
```

The start comment contains the shape type and the binding that was used. Razor bindings report the `.cshtml` path, while Liquid bindings report a virtual `.liquid` source.

### Shape rendering telemetry

The rendering of shapes emits traces and metrics, to find which shapes take time on a page. They are emitted with the standard .NET APIs, so they can be collected by OpenTelemetry, `dotnet-counters`, `dotnet-trace`, or any other listener. When nothing listens, rendering a shape only checks whether something listens.

| Source | Name | Description |
| --- | --- | --- |
| `ActivitySource` | `OrchardCore.DisplayManagement` | An activity named `Render shape` for each rendered shape, displayed as `Render shape {type}`, with the `orchardcore.shape.type` and `orchardcore.shape.binding` (the template or the code that rendered it) tags. Activities of nested shapes are children of the activity of their parent shape. |
| `Meter` | `OrchardCore.DisplayManagement` | The `orchardcore.display.shapes_rendered` counter of the rendered shapes, and the `orchardcore.display.shape.duration` histogram of the rendering durations in seconds, including their child shapes, tagged with `orchardcore.shape.type`. |

As a page can render hundreds of shapes, these sources are not collected unless they are added explicitly. The shapes slower than a threshold are traced by default, see [OpenTelemetry](../OpenTelemetry/README.md#investigating-performance). For instance, with OpenTelemetry:

```csharp
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddSource(DisplayManagementDiagnostics.ActivitySourceName))
    .WithMetrics(metrics => metrics.AddMeter(DisplayManagementDiagnostics.MeterName));
```

Or to watch the number of rendered shapes and the slowest shape types of a running application:

```bash
dotnet-counters monitor --name OrchardCore.Cms.Web --counters OrchardCore.DisplayManagement
```

### Date time shapes

#### `DateTime`

Renders a `Date` and `Time` value using the TimeZone of the request, in a `<time>` element whose `datetime` attribute is the UTC date and time.

| Parameter | Type        | Description                                                                                                                                                                                                   |
|-----------|-------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `Utc`     | `DateTime?` | The date and time to render. If not specified, the current time will be used.                                                                                                                                 |
| `Format`  | `string`    | The .NET format string. If not specified the long format `dddd, MMMM d, yyyy h:mm:ss tt` will be used. The accepted format can be found at <https://msdn.microsoft.com/en-us/library/8kb3ddd4(v=vs.110).aspx> |

Example:

:::code-group

```liquid title="Liquid"
{{ "DateTime" | shape_new: utc: Model.ContentItem.CreatedUtc, format: "MMMM d, yyyy" | shape_render }}
```

```razor title="Razor"
<datetime utc="@contentItem.CreatedUtc" format="MMMM d, yyyy" />
```

:::

Result:

```html
<time datetime="2019-04-30 12:30:00Z">April 30, 2019</time>
```

#### `TimeSpan`

Renders a relative textual representation of a `Date` and `Time` interval, in a `<time>` element whose `datetime` attribute is the `Utc` date and time.

| Parameter | Type        | Description                                                                 |
|-----------|-------------|-----------------------------------------------------------------------------|
| `Utc`     | `DateTime?` | The initial date and time. If not specified, the current time will be used. |
| `Origin`  | `DateTime?` | The current date and time. If not specified, the current time will be used. |

Tag helper example:

```html
<timespan utc="@contentItem.CreatedUtc" />
```

Result:

```html
<time datetime="2019-04-27 12:30:00Z">3 days ago</time>
```

#### Rendering a date as text

The `DateTime` and `TimeSpan` shapes render an HTML element, so don't use them where only text is allowed, such as in an attribute, a `<title>` or an `<option>`. Convert the date to the time zone of the request and format it instead:

:::code-group

```liquid title="Liquid"
<span title="{{ Model.ContentItem.CreatedUtc | local | date: "%c" }}">...</span>
```

```razor title="Razor"
@using System.Globalization
@inject OrchardCore.Modules.ILocalClock LocalClock

<span title="@((await LocalClock.ConvertToLocalAsync(createdUtc)).ToString("g", CultureInfo.CurrentUICulture))">...</span>
```

:::

#### `Duration`

Renders a duration value using the given TimeSpan.

| Parameter  | Type        | Description              |
|------------|-------------|--------------------------|
| `timeSpan` | `TimeSpan?` | The time span to render. |

Tag helper example:

```html
<duration timeSpan="@TimeSpan.FromSeconds(5)" />
```

### Related articles
- [Placement](../Placement/README.md)

## Videos

This video shows how Orchard Core builds a page from shapes.

<!-- video:display-shapes -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/sslz8AD1bu8" title="Shapes: How Orchard Core Renders a Page" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video customizes the display of one content type or one content item with shape alternates.

<!-- video:display-alternates -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/NNNv1RErv2k" title="Shape Alternates: Customize the Display of One Type or One Item" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video writes a content part with its display driver.

<!-- video:content-part-create -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/HGpQ5-i4Dz4" title="Write a Content Part With a Display Driver" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
