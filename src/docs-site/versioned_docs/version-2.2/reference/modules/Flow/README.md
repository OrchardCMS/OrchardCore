---
last_update:
  date: 2024-03-18
page_authors:
  - "Antoine Griffard"
  - "Gábor Pór"
  - "Zoltán Lehóczky"
features:
  OrchardCore.Flows: Flows
---

# Flows

The Flows module provides methods to display content items directly within another content item. This is achieved with the Flow Part and the Bag Part.

A good example of this would be a page with an FAQ section in it. A FAQ content type might have a question and an answer field, and the content editor can add new FAQs directly when editing the page.

## Empty flows and bags

Flows and Bags that do not contain any content items will be displayed with a different shape name. For empty Flows, the shape name is `FlowPart_Empty`; for empty Bags, it's `BagPart_Empty`.

This allows you to conditionally show or hide empty Flows or Bags. For example, to hide a Flow part that has no items, you can add this to your placement file:

```json
  "FlowPart_Empty": [
    {
      "place": "-"
    }
  ]
```

And if you'd like to use the same template for Flow parts that have items and Flow parts that have no items, you could add this:

```json
  "FlowPart_Empty": [
    {
      "shape": "FlowPart"
    }
  ]
```

## Videos

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/ufEhMXYZPy4" title="Flow editor UI improvements - Orchard Core Demo" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/9gARrrvoAY4" title="Creating Pages in Orchard Core and live preview - Dojo Course 3 (04)" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/JYES1i6BdWs" title="Listing and querying content items on the UI in Orchard Core - Dojo Course 3 (16)" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
