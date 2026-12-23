# Shapes

Orchard Core builds its user interface from **shapes**. A shape is a node of a tree:
a type, which selects the template that renders it, a model, which holds the data
given to the template, and child shapes. The tree is assembled first, then each shape
writes its HTML to the output of the page.

This indirection lets a module provide a default rendering while an application or
theme changes a specific content type, display type, field, or individual shape
without changing the module.

## Create and render a first shape

A shape is created from its type and its model, a regular class:

```csharp
public class CarViewModel
{
    public string Brand { get; set; }
    public string Color { get; set; }
}
```

In a Razor template, `DisplayAsync` renders a shape where it is called:

```cshtml
@await DisplayAsync(new Shape("Car", new CarViewModel { Brand = "Toyota", Color = "Blue" }))
```

Orchard Core looks for the template of the `Car` shape type. The simplest one is a Razor
file named `Views/Car.cshtml`, which declares the type of its model:

```cshtml
@model CarViewModel

<div>A @Model.Color @Model.Brand car.</div>
```

The `<shape>` tag helper renders the same template. Its attributes set the properties of
the model by their names:

```cshtml
<shape type="Car" brand="Toyota" color="Blue" />
```

The same operation in Liquid uses `shape_new` and `shape_render`:

```liquid
{{ "Car" | shape_new: brand: "Toyota", color: "Blue" | shape_render }}
```

### Render a shape outside of a view

From a service, create the shape in the same way, and inject `IShapeRenderer` to render it:

```csharp
var shape = new Shape("Car", new CarViewModel { Brand = "Toyota", Color = "Blue" });

var html = await _shapeRenderer.RenderToStringAsync(shape);
```

`IShapeRenderer` has these methods:

| Method | Purpose |
| --- | --- |
| `RenderAsync(shape, output)` | Writes the shape to a `TextWriter`. |
| `CaptureAsync(shape)` | Returns the rendered shape as `IHtmlContent`, to write it later. |
| `RenderToStringAsync(shape)` | Returns the rendered shape as a string, for instance for a JSON response or an email. |

They render nothing for a `null` shape, and they work in an endpoint or a controller that
has no view. To only render the shapes that display drivers placed in a zone, without the
template of the shape itself, render the zone:

```csharp
var content = await _shapeRenderer.RenderToStringAsync(shape.GetZone("Content"));
```

The [Display Management](../../reference/modules/DisplayManagement/README.md)
reference also describes the `<shape>` tag helper and the equivalent Liquid
filters.

## Understand the shape contract

`Shape` is a sealed class. A shape doesn't hold data by itself: the data is in its model,
which can be any object, such as a view model, a content item, or a string. Its main
members are:

| Member | Purpose |
| --- | --- |
| `Type` | The shape type, which is the name of its default template. |
| `Model` | The model given to the template. |
| `Content` | Some HTML that is rendered instead of using a template. |
| `Items`, `Add()`, `GetItem()`, `RemoveItem()` | The ordered child shapes. |
| `Zones`, `GetZone()`, `GetOrAddZone()`, `HasZone()` | The named containers of child shapes. |
| `Alternates`, `Wrappers` | More specific templates, and the shape types rendered around this one. |
| `Name` | Name of this shape inside its parent. |
| `DisplayType` | Display context, such as `Detail`, `Summary`, or `Edit`. Placement and alternate providers can use it. |
| `Differentiator` | Distinguishes multiple uses of the same shape type, such as two fields. |
| `Position` | Ordering position inside the parent shape. |
| `Prefix` | HTML field prefix used while rendering editors. |
| `Tab`, `Card`, `Column` | Groups used by the content zones. |
| `Id`, `TagName`, `Classes`, `Attributes` | Optional hints for generating an HTML element. |
| `Cache()` | Caches the rendered shape, see [Dynamic Cache](../../reference/modules/DynamicCache/README.md). |

`DisplayType` does not by itself change the template name. Display drivers and
shape table providers use it to add display-type alternates and to select
placement rules.

A shape is not thread-safe. It belongs to the request that renders it.

### Read the shape in a template

In a Razor template, `Model` is the model of the shape, with the type declared by
`@model`, and `Shape` is the shape itself:

```cshtml
@model CarViewModel

<div class="car car-@Shape.DisplayType">A @Model.Color @Model.Brand car.</div>
```

The model given to the template must have the declared type, otherwise rendering throws an
exception that names both types. Use `@model Shape` in a template that only reads the
shape, such as one that renders its items or its zones.

These helpers render the shape of the template and its children:

| Helper | Purpose |
| --- | --- |
| `@await DisplayAsync(shape)` | Renders a shape. |
| `@await DisplayItemsAsync()` | Renders the items of the shape of this template. |
| `@await DisplayZoneAsync("Content")` | Renders a zone of the shape of this template. |
| `@if (HasZone("Content"))` | Whether a zone has something to render. |
| `@await DisplayChildContentAsync()` | In the template of a wrapper, renders what it wraps. |
| `await CaptureAsync(shape)` | Returns the rendered shape as `IHtmlContent`, for instance for the value of an attribute. |

The `Display…` helpers write to the page where they are called. Use `CaptureAsync` to use
the result as a value.

These helpers, except `DisplayAsync` and `CaptureAsync`, need the shape of the template.
In the view of a controller, which isn't the template of a shape, render a zone of the
shape in your view model with `@await DisplayAsync(Model.GetZone("Content"))`.

### Read the shape in Liquid

In a Liquid template, `Model` is the shape. A member is searched in the model of the shape,
its arguments, its zones, its own members such as `Items`, and then among the names of its
items. `Model.Metadata` gives the members of the shape that describe it:

```liquid
<div class="car car-{{ Model.Metadata.DisplayType }}">A {{ Model.Color }} {{ Model.Brand }} car.</div>
```

### Models created by name

The `<shape>` tag helper and the Liquid filters don't know the type of the model that
goes with a shape type. They create the shape with named arguments, and a Razor template
that declares `@model CarViewModel` gets a `CarViewModel` whose properties are set from
the arguments of the same names, ignoring the case. Values are converted to the type of
the properties.

The model must have a parameterless constructor. An argument that has no matching property
remains available in `Shape.Arguments`:

```cshtml
@if (Shape.Arguments?.TryGetValue("Badge", out var badge) == true)
{
    <span>@badge</span>
}
```

### HTML properties

The `Id`, `TagName`, `Classes`, and `Attributes` members let a shape carry HTML
hints without carrying HTML. `GetTagBuilder()` turns these hints into a
`TagBuilder`:

```csharp
var shape = new Shape("Car", model)
{
    Id = "featured-car",
    TagName = "article",
};

shape.Classes.Add("car");
shape.Classes.Add("car--featured");
shape.Attributes["data-brand"] = "Toyota";
```

The template can use those values consistently:

```cshtml
@model CarViewModel
@{
    var tagBuilder = Shape.GetTagBuilder("div");
}

@tagBuilder.RenderStartTag()
A @Model.Color @Model.Brand car.
@tagBuilder.RenderEndTag()
```

`GetTagBuilder()` defaults to a `span` when neither `TagName` nor a default tag
name is supplied.

## Follow the rendering pipeline

Rendering a shape performs these steps:

1. Write its `Content` and stop, when it has some.
2. Run the render filters, for instance the dynamic cache, which can write a cached result
   and stop.
3. Run the displaying handlers of the shape type, then the ones of the shape.
4. Select the template by checking the alternates from highest to lowest priority, then
   the shape type and its fallback types.
5. Render the template inside the templates of the wrappers.

Everything is written to the output of the page as the templates run. The handlers of a
shape run once, even if the shape is rendered several times.

If no template can be found, rendering throws an `InvalidOperationException`
that names the missing shape type and active theme.

### Bindings, descriptors, and the shape table

A **shape binding** is the delegate that renders one shape. It can come from:

- A Razor template.
- A Liquid template.
- A method marked with `[Shape]`.
- An `IShapeTemplateSource`, which provides templates that aren't files, such as the ones
  edited in the admin.

A **shape descriptor** stores the configuration of a shape type: its bindings, displaying
handlers, default placement, and wrappers.

The **shape table** contains the descriptors and bindings available for the
current tenant and active theme. `IShapeTableProvider` implementations build and
alter that table. The startup application has the highest override priority,
followed by the active theme and its base themes, then modules in dependency
order.

Descriptors are cached across tenants by provider type and feature.
`ShapeTableBuilder.ExcludedFeatureIds` identifies features already cached for
the current provider type, not features described by other providers. Module
templates are associated with each enabled feature of the module, so their
availability does not depend on tenant activation order.

For normal customization, add a template to the active theme rather than working
with the shape table directly.

## Name templates and shape types correctly

Templates can be placed in these directories:

- `Views`
- `Views/Items`
- `Views/Parts`
- `Views/Fields`
- `Views/Elements`

Templates below `Views/Parts`, `Views/Fields`, and `Views/Elements` automatically
receive the corresponding `Parts_`, `Fields_`, or `Elements_` prefix.

Template filenames use punctuation that is converted to canonical shape names:

- A hyphen (`-`) becomes a double underscore (`__`). This is a **breaking
  separator** that creates fallback levels.
- A dot (`.`) becomes a single underscore (`_`). This is a **non-breaking
  separator**.
- When the final dot appears after the final hyphen, the suffix is interpreted as
  a display type and inserted before the first `__`.

| Canonical binding name | Razor or Liquid filename |
| --- | --- |
| `Car` | `Car.cshtml` or `Car.liquid` |
| `Car_Color__Blue` | `Car.Color-Blue.cshtml` or `Car.Color-Blue.liquid` |
| `Content__BlogPost` | `Content-BlogPost.cshtml` or `Content-BlogPost.liquid` |
| `Content_Summary__BlogPost` | `Content-BlogPost.Summary.cshtml` or `Content-BlogPost.Summary.liquid` |
| `Fields_Common_Text__FirstName` | `Views/Fields/Common.Text-FirstName.cshtml` or `.liquid` |

For example, `Content-BlogPost.Summary.cshtml` is harvested as the binding
`Content_Summary__BlogPost`, not `Content__BlogPost_Summary`.

!!! note
    Use canonical names such as `Content_Summary__BlogPost` in C# APIs,
    `placement.json`, and alternates. Use the filename form such as
    `Content-BlogPost.Summary.cshtml` only for template files.

See [Templates](../../reference/modules/Templates/README.md) for the complete
list of content, part, field, widget, and editor alternates.

## Specialize rendering with alternates

An alternate is another fully qualified template name that may render a shape.
Alternates are useful when the shape type is reusable but one context needs a
more specific template.

```csharp
var shape = new Shape("Car", new CarViewModel { Brand = "Toyota", Color = "Blue" });

shape.AddAlternate("Car_Color__Blue");
shape.AddAlternate("Car_Brand__Toyota");
```

Alternates added later have higher priority. The template is searched in this order:

1. `Car_Brand__Toyota`
2. `Car_Color__Blue`
3. `Car`

The matching template filenames are:

1. `Car.Brand-Toyota.cshtml`
2. `Car.Color-Blue.cshtml`
3. `Car.cshtml`

Do not add the base type itself as an alternate; it is checked after all
alternates.

Shape types containing `__` also fall back by removing the last segment. For
example, a type or alternate named `Car__Toyota__Hybrid` falls back through:

1. `Car__Toyota__Hybrid`
2. `Car__Toyota`
3. `Car`

This fallback is separate from the explicit `Alternates` collection.

Orchard Core adds many alternates automatically. Content shapes, for example, can
receive alternates for their content type, display type, alias, slug, and other
context. Prefer those standard alternates to conditionals inside a shared
template.

### Add alternates consistently with a shape table provider

When shapes of the same type are created in multiple places, an
`IShapeTableProvider` centralizes their conventions:

```csharp
internal sealed class CarShapeTableProvider : ShapeTableProvider
{
    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("Car")
            .OnDisplaying(context =>
            {
                var car = context.Shape.GetModel<CarViewModel>();

                context.Shape.AddAlternate($"Car_Color__{car.Color}");
                context.Shape.AddAlternate($"Car_Brand__{car.Brand}");
            });

        return ValueTask.CompletedTask;
    }
}
```

Register it with the feature:

```csharp
services.AddShapeTableProvider<CarShapeTableProvider>();
```

`OnDisplaying` runs before the template is selected, so it can derive alternates from
the model. Values used in template names should be controlled, canonical identifiers
rather than arbitrary user input.

### Share the alternates of many shapes

`AlternateSet` is an immutable, ordered set of names. The template selected for a set is
cached with it, so a set used by many shapes is only searched once. When the
alternates only depend on a few values, keep the sets in an `AlternateCache<TKey>`:

```csharp
private static readonly AlternateCache<(string Color, string Brand)> s_alternates = new(
    static key => [$"Car_Color__{key.Color}", $"Car_Brand__{key.Brand}"]);

// In the handler:
context.Shape.AddAlternates(s_alternates.Get((car.Color, car.Brand)));
```

The sets are kept for the life of the application, so only use keys that have a limited
number of values, such as a content type or a display type, and never an identifier of a
content item.

## Wrap a shape

Wrappers render around a shape without replacing its selected template:

```csharp
shape.AddWrapper("Panel");
```

`Views/Panel.cshtml` receives the same shape and the same model, and
`DisplayChildContentAsync()` renders what it wraps:

```cshtml
<section class="panel">
    @await DisplayChildContentAsync()
</section>
```

In Liquid, `{{ Model.Metadata.ChildContent }}` holds what the template wraps.

The first wrapper added is the innermost; each later wrapper surrounds the previous one.
A wrapper that has no template is ignored.

Alternates and wrappers solve different problems:

| Feature | Effect |
| --- | --- |
| Alternate | Selects a different template for the shape itself. |
| Wrapper | Renders another template around the selected one. |

Both can be added from code, a metadata tag helper, or `placement.json`.

## Compose shapes with items

A shape can contain ordered child items. `Add()` accepts shapes, `IHtmlContent`, and
strings, which are HTML encoded:

```csharp
var garage = new Shape("Garage");

garage.Add(new Shape("Car", secondCar), "2");
garage.Add(new Shape("Car", firstCar), "1");
garage.Add("Open every day", "after");
```

The `Items` collection is sorted when it is read. Positions use numeric,
hierarchical ordering rather than string ordering: `1`, `1.1`, `2`, and `10`
appear in that order. `before` and `after` place items at the beginning and end
of the numeric range, and an empty position is treated as `0`.

Any non-numeric position (for example the value produced by `PrefixPosition()`,
which alphabetizes sibling menu items) sorts *after* `after`, because `before`
and `after` are anchors within the numeric range rather than absolute terminals.
When an item must sort truly first or truly last regardless of every other
position, including free text, use the `start` and `end` sentinels. The full
order is:

```
start  <  before  <  numbers  <  after  <  free-text  <  end
```

Like `before`/`after`, the sentinels support sub-ordering, so `end.50` sorts
before `end.100`, and a bare `end` sorts before both.

A container template normally renders its items at once:

```cshtml
<ul class="garage">
    @await DisplayItemsAsync()
</ul>
```

Or one by one, to write something around them:

```cshtml
@foreach (var item in Shape.Items)
{
    <li>@await DisplayAsync(item)</li>
}
```

## Understand layouts and zones

A zone is a named container of child shapes. Any shape can have zones:

```text
Layout
|-- Header
|   |-- Branding
|   `-- Menu
|-- Content
|   `-- Content
|       |-- TitlePart
|       `-- HtmlBodyPart
`-- Footer
    `-- Copyright
```

`ILayoutAccessor.Layout` gets or creates the request's `Layout` shape.
Its zones are regular shapes of the type `Zone`.

```csharp
_layoutAccessor.Layout
    .GetOrAddZone("Header")
    .Add(new Shape("Menu"), "5");
```

`GetOrAddZone` creates a zone the first time something is added to it. `GetZone` returns
`null` when the zone doesn't exist, and `HasZone` returns whether it has something to
render. Zone names are case-sensitive.

```cshtml
@if (HasZone("Header"))
{
    <header>
        @await DisplayZoneAsync("Header")
    </header>
}
```

The zones of the layout are rendered before the layout itself. Adding a shape to a zone
that is already rendered throws an `InvalidOperationException`.

The content shapes built by display managers also hold zones, but those child
zones use the type `ContentZone`. A `ContentZone` renders items directly unless
one or more children have a tab, a card, or a column. When there are some, it builds the
corresponding grouping container shapes in this order: tabs, then cards, then columns.

The active theme defines which layout zones are meaningful. Placement determines
which generated shapes are added to those zones.

## Produce shapes with display drivers

Most content, content part, and content field shapes come from display drivers.
A driver returns an `IDisplayResult`; `ShapeResult` is the result that creates,
configures, and places one shape.

```csharp
internal sealed class ProductPartDisplayDriver
    : ContentPartDisplayDriver<ProductPart>
{
    public override IDisplayResult Display(
        ProductPart part,
        BuildPartDisplayContext context)
    {
        return Initialize<ProductViewModel>("ProductPart", model =>
        {
            model.Title = part.Title;
            model.Price = part.Price;
        })
        .Location("Detail", "Content:5")
        .Location("Summary", "Content:1");
    }
}
```

`Initialize<TModel>()` creates a shape whose type is `ProductPart` and whose model is a
`ProductViewModel`. The locations are driver defaults for the `Detail` and `Summary`
display types.

Drivers can use:

| Method | Purpose |
| --- | --- |
| `Initialize<TModel>()` | Create a shape with a new model, and initialize it. |
| `View()` | Create a shape with an existing model, or without a model. |
| `Factory()` | Return a shape created by a delegate. |
| `Combine()` | Return multiple display results. |

`ShapeResult` resolves the placement first, so the model of a hidden or non-matching
result is never created. When the shape is created, `ShapeResult`
sets its name, differentiator, display type, prefix, grouping, alternates,
wrappers, and position, then adds it to the selected zone.

`Displaying()` runs an action when the shape is about to be rendered, for instance to load
data that isn't needed when the rendered shape is found in the cache:

```csharp
return Initialize<ProductViewModel>("ProductPart", model => model.Title = part.Title)
    .Displaying<ProductViewModel>(async model => model.Reviews = await _reviews.GetAsync(part.ContentItem.ContentItemId))
    .Cache("product-reviews", cache => cache.AddContext("contentitemid:" + part.ContentItem.ContentItemId))
    .Location("Detail", "Content:5");
```

### Differentiators

A differentiator identifies one use of a reusable shape type. For example, all
text fields may use the `TextField` shape type, while differentiators such as
`Article-Subtitle` and `Article-Description` let placement target each field
independently.

Content part and field driver base classes set their standard differentiators.
Custom display results can call `.Differentiator("value")`.

## Control location with placement

Driver locations are defaults. A module, theme, or startup application can
override them with `placement.json`:

```json
{
  "ProductPart": [
    {
      "place": "Content:3",
      "displayType": "Detail",
      "alternates": [ "ProductPart_Featured" ],
      "wrappers": [ "Panel" ]
    },
    {
      "place": "-",
      "displayType": "Summary"
    }
  ]
}
```

The first rule moves the detail shape, adds an alternate, and wraps its output.
The second rule hides the summary shape. Rules can also filter by differentiator,
content type, content part, and request path.

Placement can substitute the logical shape type:

```json
{
  "ProductPart": [
    {
      "place": "Content:3",
      "shape": "ProductCard"
    }
  ]
}
```

This changes the `Type` of the shape to `ProductCard`. It clears the shape's existing
alternates and wrappers before applying any alternates and wrappers from the
matching placement rule. The model stays the same, so the `ProductCard` template must
declare the same `@model`.

See [Placement](../../reference/modules/Placement/README.md) for its complete
syntax, precedence, position rules, grouping, and differentiator patterns.

## Render a shape as another type

`DisplayAsAsync()` renders the model, the items and the zones of a shape with the template
of another shape type:

```cshtml
@await DisplayAsAsync(Shape, "CompactCar")
```

The shape isn't changed: the other type is rendered from a copy, without the alternates,
the wrappers and the cache settings of the shape. Its template must accept the same
model. In C#, `shape.WithType("CompactCar")` creates this copy.

A template selected by an alternate can use it to render the default template of its own
shape, and add something around it:

```cshtml
<div class="featured">
    @await DisplayAsAsync(Shape, Shape.Type)
</div>
```

In Liquid, change the shape with the
[`shape_clear_alternates` and `shape_type`](../../reference/modules/Liquid/README.md) tags
before rendering it.

## Define a template in code

When a small rendering function is more appropriate than a file, implement
`IShapeAttributeProvider` and mark a method with `[Shape]`. The method writes to the
context it receives, and returns a `ValueTask`:

```csharp
internal sealed class CarShapes : IShapeAttributeProvider
{
    [Shape]
    public static ValueTask Car(ShapeRenderContext context)
    {
        var car = context.GetModel<CarViewModel>();
        var tagBuilder = context.Shape.GetTagBuilder("div");
        tagBuilder.InnerHtml.Append($"A {car.Color} {car.Brand} car.");

        context.Write(tagBuilder);

        return ValueTask.CompletedTask;
    }
}
```

Register the provider:

```csharp
services.AddShapeAttributes<CarShapes>();
```

When `[Shape]` has no argument, the method name is the shape type. `ShapeRenderContext`
gives access to the shape, its model, the output, and the services, and it renders other
shapes:

| Member | Purpose |
| --- | --- |
| `Shape`, `GetModel<TModel>()` | The shape and its model. |
| `Write(string)`, `Write(IHtmlContent)` | Writes some text, HTML encoded, or some HTML. |
| `Output`, `HtmlEncoder` | The output of the page, to write HTML without allocations. |
| `RenderAsync(shape)`, `CaptureAsync(shape)` | Renders another shape. |
| `RenderItemsAsync()`, `RenderZoneAsync(name)` | Renders the items or a zone of the shape. |
| `RenderChildContentAsync()` | Renders what a wrapper wraps. |
| `Services` | The services of the request. |

A static method doesn't need an instance of the class. An instance method can use
the services injected in the constructor, and the class is then created for each scope.

An `IShapeTableProvider` can also define a template with `BoundAs()`. Attribute
providers are usually simpler, while shape table providers are useful when placement,
alternates, wrappers, and handlers must be configured together.

## Use hooks carefully

There is one hook on a shape, which runs once, before its template is selected and only
when it isn't found in the cache. It can be set at three scopes, which run in this order:

| Scope | API |
| --- | --- |
| One shape type | `IShapeTableProvider` with `OnDisplaying()` |
| One display result | `ShapeResult.Displaying()` |
| One shape instance | `Shape.OnDisplaying()` |

Use it to add alternates, to add child shapes, or to load what the template needs. An
alternate added in a handler has a higher priority than the ones the shape already has. An
exception thrown by a handler stops the rendering of the page, as one thrown by a template.

To run something around the rendering of every shape, implement `IShapeRenderFilter`:

```csharp
internal sealed class TimingFilter : IShapeRenderFilter
{
    public async ValueTask RenderAsync(Shape shape, TextWriter output, ShapeRenderNext next)
    {
        var timestamp = Stopwatch.GetTimestamp();

        try
        {
            await next.RenderAsync(shape, output);
        }
        finally
        {
            Record(shape.Type, Stopwatch.GetElapsedTime(timestamp));
        }
    }
}
```

```csharp
services.AddScoped<IShapeRenderFilter, TimingFilter>();
```

A filter can write something else without calling `next`, or give it another writer to
change the result. As it runs for each shape of a page, prefer a handler of a shape type
when it is enough.

## Diagnose binding and placement problems

Enable **Settings → Debugging → Write shape debug information** to add
comments around rendered shapes:

```html
<!--shape-start type:Menu bindings:Menu__Main => Themes/Contoso/Views/Menu-Main.cshtml (razor) -->
...
<!--shape-end type:Menu -->
```

The comments show the logical type and the Razor, Liquid, or code binding that
rendered it. They are the fastest way to confirm which alternate won.

When an override is not selected, check:

1. The shape's `Type`, `DisplayType`, and ordered `Alternates`.
2. Whether code uses a canonical binding name while the file uses the filename
   form.
3. Whether the template is under a harvested `Views` directory.
4. Whether a later-added alternate has higher priority.
5. Whether placement changed the shape type or cleared alternates and wrappers.
6. Whether the active theme or startup application overrides the module binding.

When rendering fails because the model has another type than the one the template expects,
the template declares a `@model` that isn't the model of the shape type. Look at the
template of the module to find it.

For location problems, check the shape type and differentiator against the
matching `placement.json` rule.

## Summary

A `Shape` is a node with a type, a model, ordered child items, zones, and hints about how
to render it. Code creates shapes with `new Shape(type, model)`, display drivers and
placement compose them into zones, and `IShapeRenderer` renders each one with its most
specific available template. Alternates replace a template, and wrappers surround its
output.

The central naming rule is:

- Use canonical names with `_` and `__` in APIs and metadata.
- Use dots and hyphens in Razor and Liquid filenames.
- Add alternates from least to most specific because the last alternate wins.

## Video

This video shows how Orchard Core builds a page from shapes.

<!-- video:display-shapes -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/sslz8AD1bu8" title="Shapes: How Orchard Core Renders a Page" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

## Related topics

- [Customize the Display](README.md)
- [Display Management](../../reference/modules/DisplayManagement/README.md)
- [Templates and Alternates](../../reference/modules/Templates/README.md)
- [Placement](../../reference/modules/Placement/README.md)
- [Liquid](../../reference/modules/Liquid/README.md)
