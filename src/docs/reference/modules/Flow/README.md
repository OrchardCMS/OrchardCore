# Flows (`OrchardCore.Flows`)

The Flows module provides methods to display content items directly within another content item. This is achieved with the Flow Part and the Bag Part.

A good example of this would be a page with an FAQ section in it. A FAQ content type might have a question and an answer field, and the content editor can add new FAQs directly when editing the page.

## Widget widths in the editor

The Standard and Blocks Flow editors display widgets without `FlowMetadata` at full width, including widgets authored through an API or imported from a recipe. To specify a width, add `FlowMetadata` to the embedded widget alongside its content parts, for example `"FlowMetadata": { "Size": 50, "Alignment": "Right" }`. `Size` is a percentage of the row. Existing explicit widths are preserved when editing or publishing the containing content item.

Bag editors display their items at full width and do not require `FlowMetadata`. A Flow nested inside a Bag uses the same Flow width rules as a top-level Flow.

## Empty Flows and Bags

Flows and Bags that do not contain any content items will be displayed with a different shape name. For empty Flows, the shape name is `FlowPart_Empty`; for empty Bags, it's `BagPart_Empty`.

This allows you to conditionally show or hide empty Flows or Bags. For example, to hide a Flow part that has no items, you can add this to your placement file:

```json
{
    "FlowPart_Empty": [
        {
            "place": "-"
        }
    ]
}
```

And if you'd like to use the same template for Flow parts that have items and Flow parts that have no items, you could add this:

```json
{
    "FlowPart_Empty": [
        {
            "shape": "FlowPart"
        }
    ]
}
```

## Placement

For front-end placement, the `FlowPart` display shape uses the part name as its differentiator.

For example, to hide a standard `FlowPart` on the front end:

```json
{
    "FlowPart": [
        {
            "differentiator": "FlowPart",
            "place": "-"
        }
    ]
}
```

To hide or move the **editor** in the admin UI, target the `ContentPart_Edit` wrapper shape instead of `FlowPart_Edit`. The wrapper differentiator is `{ContentType}-{PartName}`.

For example, to hide the `FlowPart` editor row on a `LandingPage` content type:

```json
{
    "ContentPart_Edit": [
        {
            "differentiator": "LandingPage-FlowPart",
            "place": "-"
        }
    ]
}
```

`FlowPart_Edit` only targets the inner editor shape. Use `ContentPart_Edit` when you need to hide or move the whole editor row, including its wrapper, label, and description.

## Blocks Editor

The blocks editor provides an alternative editor for FlowPart and BagPart that uses a modal-based content type picker instead of the standard dropdown menu. Content types displayed in the picker can be organised with categories and thumbnails. See [Content Type Settings for Block Pickers](../ContentTypes/README.md#content-type-settings-for-block-pickers) for configuration details.

### Enabling the Blocks Editor

To enable the blocks editor for a FlowPart or BagPart, set the **Editor** option to `Blocks` in the content type definition.

This can be done in the admin UI:

1. Navigate to **Design → Content definition → Content types**
2. Edit the content type containing the FlowPart or BagPart
3. Click **Edit** on the FlowPart or BagPart
4. Set the **Editor** field to `Blocks`

Or programmatically using a migration:

```csharp
_contentDefinitionManager.AlterTypeDefinition("MyContentType", type => type
    .WithPart("BagPart", part => part
        .WithEditor("Blocks")
    )
);
```

## Videos

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/ufEhMXYZPy4" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/9gARrrvoAY4" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/JYES1i6BdWs" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video builds a page from widgets with the Flow part.

<!-- video:flows-flow-part -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/kuIT3d1zubg" title="Flow Part: Build Pages From Widgets" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video embeds content items inside another content item with the Bag part.

<!-- video:flows-bag-part -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/EBz1f1Bgcgw" title="Bag Part: Embed Content Items Inside a Content Item" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video writes templates and alternates for the widgets of a Flow part and a Bag part.

<!-- video:flows-templates -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/bWLqMEdn8ec" title="Flow and Bag Parts: Templates and Alternates for Their Widgets" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video builds a company website with the Agency theme.

<!-- video:build-a-company-website -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/8z2sq65-xWs" title="Build a Company Website With the Agency Theme" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video builds a landing page with flows, widgets and layers.

<!-- video:build-a-landing-page -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/ta8TipzNdOs" title="Build a Landing Page With Flows, Widgets and Layers" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
