---
features:
  OrchardCore.Flows: Flows
---

# Bag

The BagPart is part of the Flows module, and is a content part that can contain multiple types of content items directly within it.

They are stored in the database as one single document, which makes them very powerful.

The BagPart shares a lot of similarities with the FlowPart in design, the difference is that with the BagPart you are able to specify exactly which content types can be contained within it.

This is done through the Settings for the BagPart.

BagParts may also be added to a Content Type Definition as a NamedPart. This allows one container item to have multiple BagParts.

An example of this can be found in TheAgencyTheme where four Named BagParts are used.

- Services
- Portfolio
- About
- Team

## Blocks Editor

The blocks editor provides an alternative editor for BagPart that uses a modal-based content type picker instead of the standard dropdown menu. Content types displayed in the picker can be organised with categories and thumbnails. See [Content Type Settings for Block Pickers](../ContentTypes/README.md#content-type-settings-for-block-pickers) for configuration details.

### Enabling the Blocks Editor

To enable the blocks editor for a BagPart, set the **Editor** option to `Blocks` in the content type definition.

This can be done in the admin UI:

1. Navigate to **Design → Content definition → Content types**
2. Edit the content type containing the BagPart
3. Click **Edit** on the BagPart
4. Set the **Editor** field to `Blocks`

Or programmatically using a migration:

```csharp
_contentDefinitionManager.AlterTypeDefinition("MyContentType", type => type
    .WithPart("BagPart", part => part
        .WithEditor("Blocks")
    )
);
```

### Blocks Editor Settings

When the blocks editor is enabled for a BagPart, additional settings become available in the part editor options:

| Setting          | Description                                                                 |
|------------------|-----------------------------------------------------------------------------|
| Add Button Text  | Custom text for the "Add" button. Defaults to "Add Block".                  |
| Modal Title Text | Custom title for the content type picker modal. Defaults to "Select Block". |

## Templating in a decoupled manner

When templating in a decoupled manner the content items are accessed directly through the name of the BagPart.

::::tabs

:::tab[Liquid]

```liquid
{% for service in Model.ContentItem.Content.Services.ContentItems %}
    <h4 class="service-heading">{{ service.DisplayText }}</h4>
    <p class="text-muted">{{ service.HtmlBodyPart.Html | raw }}</p>
{% endfor %}
```

:::

:::tab[Razor]

```html
@foreach (var item in Model.ContentItem.Content.Services.ContentItems)
{
    <h4 class="service-heading">@item.DisplayText</h4>
    <p class="text-muted">@Html.Raw(item.Content.HtmlBodyPart.Html)</p>
}
```

:::

::::

In this example Services is a Named BagPart.

## Templating with Display Management

When templating with Liquid the `shape_build_display` filter is used on the contained items to build
the display shapes for the content items, then the `shape_render` filter is used to render these shapes.

When templating with Razor the `IContentItemDisplayManager` is used on the contained items to call `BuildDisplayAsync`
to build the display shapes for the content items, then `DisplayAsync` is used to render these shapes.

::::tabs

:::tab[Liquid]

```liquid
<section class="flow">
    {% for item in Model.ContentItems %}
        {{ item | shape_build_display: "Detail" | shape_render }}
    {% endfor %}
</section>
```

:::

:::tab[Razor]

```html
@using OrchardCore.Flows.ViewModels

@model BagPartViewModel
@inject OrchardCore.ContentManagement.Display.IContentItemDisplayManager ContentItemDisplayManager

<section class="flow">
    @foreach (var item in Model.BagPart.ContentItems)
    {
        var itemContent = await ContentItemDisplayManager.BuildDisplayAsync(item, Model.BuildPartDisplayContext.Updater, Model.Settings.DisplayType ?? "Detail", Model.BuildPartDisplayContext.GroupId);

        @await DisplayAsync(itemContent)
    }
</section>
```

:::

::::

## Template Alternates

The BagPart supports standard alternates and for a Named BagPart, you can include the name of the part, in the alternate.

`MyBag-BagPart.liquid`

`MyBag-MyNamedBagPart.liquid`

In the first example we have an alternate specifying the Content Type `MyBag` and the `BagPart`.

In the second example we have an alternate for the Content Type `MyBag`, and the Named BagPart `MyNamedBagPart`

The templates and alternate names for the Content Items contained in a BagPart are the same as standard Content Items.

:::note

More alternates are available. You can examine these using the `ConsoleLog` Razor Helper or `console_log` liquid filter.

:::

## Placement Differentiator

The name of a BagPart is used as the differentiator in `placement.json`

```json
{
    "BagPart": [
        {
            "differentiator": "MyNamedBagPart"
        }
    ]
}
```

This targets the BagPart display shape itself. For example, the following hides a named `Services` BagPart on the front end:

```json
{
    "BagPart": [
        {
            "differentiator": "Services",
            "place": "-"
        }
    ]
}
```

To hide or move the **editor** in the admin UI, target the `ContentPart_Edit` wrapper shape instead of `BagPart_Edit`. The part editor is rendered inside this wrapper, whose differentiator is `{ContentType}-{PartName}`.

For example, to hide a named `Services` BagPart on the `LandingPage` content type editor:

```json
{
    "ContentPart_Edit": [
        {
            "differentiator": "LandingPage-Services",
            "place": "-"
        }
    ]
}
```

For a non-named BagPart, use the part type as the part name:

```json
{
    "ContentPart_Edit": [
        {
            "differentiator": "LandingPage-BagPart",
            "place": "-"
        }
    ]
}
```

`BagPart_Edit` only targets the inner editor shape. If you want to hide or reposition the whole editor, including its label and description wrapper, use `ContentPart_Edit`.

## Videos

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/JYES1i6BdWs" title="Listing and querying content items on the UI in Orchard Core - Dojo Course 3 (16)" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video compares the starter recipes you can choose from when you set up a site.

<!-- video:starter-recipes -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/VtnARneJ6GY" title="Starter Recipes: Choose How Your Site Starts" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video builds a page from widgets with the Flow part.

<!-- video:flows-flow-part -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/kuIT3d1zubg" title="Flow Part: Build Pages From Widgets" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video embeds content items inside another content item with the Bag part.

<!-- video:flows-bag-part -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/EBz1f1Bgcgw" title="Bag Part: Embed Content Items Inside a Content Item" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video writes templates and alternates for the widgets of a Flow part and a Bag part.

<!-- video:flows-templates -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/bWLqMEdn8ec" title="Flow and Bag Parts: Templates and Alternates for Their Widgets" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video changes the look of your site by choosing a theme.

<!-- video:themes-choose -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/gi1KWyaQ7mI" title="Themes: Change the Look of Your Site" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video builds a company website with the Agency theme.

<!-- video:build-a-company-website -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/8z2sq65-xWs" title="Build a Company Website With the Agency Theme" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video builds a landing page with flows, widgets and layers.

<!-- video:build-a-landing-page -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/ta8TipzNdOs" title="Build a Landing Page With Flows, Widgets and Layers" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
