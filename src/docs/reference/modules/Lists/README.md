# Lists (`OrchardCore.Lists`)

A ListPart allows you to associate content items to a parent container (Ex: A blog contains a list of blog posts).

## Theming

### Shapes

These shapes are available for theming when a `ListPart` is attached to a content item.

| Name       | Display Type            | Default Location | Model Type          |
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
| `Content`     | The raw content of the part.           |
| `ContentItem` | The content item containing this part. |

### `ListPartSettings`

The following properties are available on the `ListPartSettings` class.

| Name                    | Type                                                    | Description |
|-------------------------|---------------------------------------------------------|-------------|
| `PageSize`              | The number of content items returned per page.          |
| `EnableOrdering`        | Flag to enable drag and drop ordering of content items. |
| `ContainedContentTypes` | The content types that may be contained by this part.   |

When ordering is enabled, an unfiltered admin list showing the latest versions of more than one item uses
the `List` layout and hides its layout selector, even when the site's default or the browser's preference is
`Grid`. Drag a row's handle to change its order; the change is persisted immediately. Searching or filtering
the list disables drag ordering and allows the normal admin list layout selection.

### Several lists on a content type

A content type can have several lists: `ListPart` is a reusable part, so it can be added several times as a named part. A contained item
belongs to a single list, recorded in the properties of its `ContainedPart`:

| Property            | Description                                                                 |
|---------------------|-----------------------------------------------------------------------------|
| `ListContentItemId` | The content item id of the container.                                       |
| `ListContentType`   | The content type of the container.                                          |
| `ListPartName`      | The name of the list part.                                                  |
| `Order`             | The position of the item in the list.                                       |

The list part that isn't a named part is named `ListPart`. An item without a `ListPartName` belongs to that one, so the items of a content type
that only has this list, like a blog, don't need a name.

When an item is created without a `ListPartName`, for instance by a recipe or the content API, and `ListPart` doesn't accept its content type,
it's assigned to the first list part that does.

When a content type has a single list part, all the items of the container belong to it, whatever their `ListPartName` is. With several ones,
the items of a list part that was removed from the content type aren't displayed until it's added back with the same name.

Each feature selects a list by the name of its part:

| Feature                | Without a name                      | With a name                                                              |
|------------------------|-------------------------------------|--------------------------------------------------------------------------|
| `IContainerService`    | The items of all the lists          | `new ContainedItemOptions { ListPartName = "Articles" }`                 |
| Orchard helpers        | The items of all the lists          | `Orchard.QueryListItemsAsync(contentItemId, listPartName: "Articles")`   |
| Liquid filters         | The items of all the lists          | `{{ Model.ContentItem \| list_items: "Articles" }}`                      |
| GraphQL                | The items of `ListPart`, in `list`  | `magazine { articles { contentItems { displayText } } }`                 |
| RSS feed               | The feed of `ListPart`              | `/Contents/Lists/{contentItemId}/rss?partName=Articles`                  |
| Page of the container  | The first page of all the lists     | `?partName=Articles` selects the list to filter and page                 |

With GraphQL, the `listPartName` field of the parent of a contained item returns the name of its list part, when it has one.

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

## Orchard Helpers

### QueryListItemsCountAsync

Returns the count of `IEnumerable<ContentItem>` satisfying the given predicate, optionally only for the list part with the given `listPartName`.

### QueryListItemsAsync

Returns the `IEnumerable<ContentItem>` satisfying the given predicate, optionally only for the list part with the given `listPartName`.

## Liquid Tags

### list_count

The `list_count` filter counts published content items for a given `ContentItem` object or explicit `ContentItem` id given as a string in a list.
Its optional argument is the name of the list part to count the items of.

```liquid
{{ Model.ContentItem | list_count }}
{{ Model.ContentItem | list_count: "Articles" }}
```

### list_items

The `list_items` filter loads published content items for a given `ContentItem` object or explicit `ContentItem` id given as a string in a list.
Its optional argument is the name of the list part to load the items of.

```liquid
{% assign articles = Model.ContentItem | list_items: "Articles" %}
```

## Videos

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/a3yyR27vdQQ" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/JYES1i6BdWs" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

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

## Lucene Indexing

**Breaking Change**: Every content item that is contained in a list has a `ContainedPart` associated with it.
The indexed data in Lucene before Orchard Core 1.1 was:

`"Content.ContentItem.ListContentItemId"`

After 1.1 this has changed for also including the display order, so it is now:

`"Content.ContentItem.ContainedPart.ListContentItemId"`
and  
`"Content.ContentItem.ContainedPart.Order"`
