---
features:
  OrchardCore.Lists: Lists
---

# Lists

A ListPart allows you to associate content items to a parent container (Ex: A blog contains a list of blog posts).

## Theming

### Shapes

These shapes are available for theming when a `ListPart` is attached to a content item.

| Name       | Display type            | Default location | Model type          |
|------------|-------------------------|------------------|---------------------|
| `ListPart` | `Detail`, `DetailAdmin` | `Content:10`     | `ListPartViewModel` |

### `ListPartViewModel`

The following properties are available on the `ListPartViewModel` class.

| Property                          | Type                                 | Description                            |
|-----------------------------------|--------------------------------------|----------------------------------------|
| `ListPart`                        | `ListPart`                           | The `ListPart` instance.               |
| `ContentItems`                    | `IEnumerable<ContentItem>`           | The content items the part is made of. |
| `ContainedContentTypeDefinitions` | `IEnumerable<ContentTypeDefinition>` | The content types the list accepts.    |
| `Context`                         | `BuildPartDisplayContext`            | The current display context.           |
| `Pager`                           | `dynamic`                            | The pager for the list.                |

### `ListPart`

The following properties are available on the `ListPart` class.

| Name          | Type                                   | Description |
|---------------|----------------------------------------|-------------|
| `Content`     | `dynamic` | The raw content of the part. |
| `ContentItem` | `ContentItem` | The content item containing this part. |

### `ListPartSettings`

The following properties are available on the `ListPartSettings` class.

| Name                    | Type                                                    | Description |
|-------------------------|---------------------------------------------------------|-------------|
| `PageSize`              | `int` | The number of content items returned per page. |
| `EnableOrdering`        | `bool` | Flag to enable drag and drop ordering of content items. |
| `ContainedContentTypes` | `string[]` | The content types that may be contained by this part. |

When ordering is enabled, an unfiltered admin list showing the latest versions of more than one item uses
the `List` layout and hides its layout selector, even when the site's default or the browser's preference is
`Grid`. Drag a row's handle to change its order; the change is persisted immediately. Searching or filtering
the list disables drag ordering and allows the normal admin list layout selection.

### Template

The following example is used to render the items of a `ListPart` and customize the pager.  
For instance, it can be set in a file named `Blog-ListPart.liquid` to override the `Blog` content type only.

```liquid
{% for item in Model.ContentItems %}
    {{ item | shape_build_display: "Summary" | shape_render }}
{% endfor %}

{% assign previousText = "Newer Posts" | t %}
{% assign nextText = "Older Posts" | t %}
{% assign previousClass = "previous" | t %}
{% assign nextClass = "next" | t %}

{% shape_pager Model.Pager previous_text: previousText, next_text: nextText,
    previous_class: previousClass, next_class: nextClass %}

{{ Model.Pager | shape_render }}
```

## Orchard helpers

### QueryListItemsCountAsync

Returns the count of `IEnumerable<ContentItem>` satisfying the given predicate.

### QueryListItemsAsync

Returns the `IEnumerable<ContentItem>` satisfying the given predicate.

## Liquid tags

### list_count

The `list_count` filter counts published content items for a given `ContentItem` object or explicit `ContentItem` id given as a string in a list.

### list_items

The `list_items` filter loads published content items for a given `ContentItem` object or explicit `ContentItem` id given as a string in a list.

## Videos

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/a3yyR27vdQQ" title="Sorting items with the ListPart - Orchard Core Demo" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/JYES1i6BdWs" title="Listing and querying content items on the UI in Orchard Core - Dojo Course 3 (16)" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video groups content items in a container with the List part.

<!-- video:lists-overview -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/vkE32ZCRHXE" title="Lists: Group Content Items in a Container" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video sets the order of a list, the number of items per page, and the types it can contain.

<!-- video:lists-ordering-paging -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/qOUnxBy9_Tw" title="Lists: Ordering, Paging and Contained Types" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video shows a list and its items in Liquid templates.

<!-- video:lists-in-templates -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/IXGsED-FvrA" title="Lists in Templates: Liquid Filters for Containers and Their Items" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video publishes an RSS feed of your content.

<!-- video:feeds-rss -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/CbMGEGMzUcE" title="Feeds: Publish an RSS Feed of Your Content" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video builds a blog with posts, categories, tags and a menu.

<!-- video:build-a-blog -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/Wu3KvCqOhkQ" title="Build a Blog: Posts, Categories, Tags and a Menu" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

## Lucene indexing

**Breaking change**: Every content item that is contained in a list has a `ContainedPart` associated with it.
The indexed data in Lucene before Orchard Core 1.1 was:

`"Content.ContentItem.ListContentItemId"`

After 1.1 this has changed for also including the display order, so it is now:

`"Content.ContentItem.ContainedPart.ListContentItemId"`
and  
`"Content.ContentItem.ContainedPart.Order"`
