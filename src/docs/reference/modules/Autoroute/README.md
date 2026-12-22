---
features:
  OrchardCore.Autoroute: Autoroute
---

# Autoroute

This module allows you to specify custom URLs (permalinks) for your content items.

## Autoroute part

Attach this part to a content type to specify custom URLs to your content items.

Then, go to the definition of a Content Type and edit the Autoroute Part:

- Enter a Pattern using a Liquid expression that will represent the generated slug.

For example, for content with a `TitlePart` that will use it to generate the slug:

```liquid
{{ ContentItem | display_text | slugify }}
```

For instance, for a content type with a `ListPart` and a `TitlePart` (e.g.: `BlogPost` nested in a `Blog`) that will use the container and the title to generate the slug:

```liquid
{{ ContentItem | container | display_text | slugify }}/{{ ContentItem | display_text | slugify }}
```

- If you want to be able to enter a custom path when you edit a content item, check 'Allow custom path'.
- If you want to be able to set a content item as the homepage, check 'Show homepage options'.

### Using fields in patterns

Fields can also be used as part of the pattern. The following example uses a __Text field__ named `Color`, on a `Product` content type. The text is _slugified_ such that
it is compatible with a URL.

```liquid
{{ ContentItem.Content.Product.Color.Text | slugify }}
```

## Autoroute slug handle

Content items with an `Autoroute` can be retrieved by URL anywhere you can retrieve content by its slug handle (see example below). The syntax for this is `slug:<URL>`, e.g. `slug:my-blog/my-blog-post`.

## Liquid

With `Autoroute` enabled, you can retrieve content by URL in your liquid views and templates:

```liquid
{% assign my_content = Content["slug:my-blog/my-blog-post"] %}
```

or

```liquid
{% assign my_content = Content.Slug["my-blog/my-blog-post"] %}
```

## Container routing

The `AutoroutePart` supports routing of content items which are children of a parent content item.

### Container and contained definitions

### Container definition

A _container_ content item is a parent content item, which _contains_ child content items.

For example:

- A content item with a `BagPart` attached is a _container or parent_ content item.

- A `Taxonomy` is also a _container_ content item.

### Contained definition

A _contained_ content item refers to a content item which is _contained_ inside a _container_ content item.

For example:

- Content items _contained_ inside a `BagPart` are considered _contained or child_ content items.

- `Terms` of a `Taxonomy` are _contained_ by the `Taxonomy`.

_Contained_ content items are stored as part of the JSON inside the _container_ document.

### Supported containers

The `AutoroutePart` supports routing of these _container_ types.

- `BagPart` and content items _contained_ by the `BagPart`
- `Taxonomy` content items and _contained_ `Terms`

### Configuration

To enable routing of _contained_ content items the `AutoroutePart` must be configured correctly.

- Add the `AutoroutePart` to the _container or parent_ content type definition.
- Enable `Allow contained item routing` on the `AutoroutePart Settings`.
- Enable `Route Contained Items` on the _container_ content item.

Optionally, add the `AutoroutePart` to the content type definition of the _contained or child_ content items, to manage the contained item routes.

#### Path generation

By default, when the `AutoroutePart` is added to a _container_ content item and `Route Contained Items` is enabled, the generated route will be made up of the _container_ segment, then the `ContentItemId` of the _contained_ content item, and if present, the `DisplayText`.

For example:
`https://www.mysite.com/categories/47twnxzx9hs5k3dyn9j1mc5rny-travel`

To configure a friendly slug for the child content items add the `AutoroutePart` to the content type definition for those content types.

You are then able to use the `Liquid` pattern to generate a friendly slug.

For example:
`https://www.mysite.com/categories/travel`

Routing is, by default, relative to the parent, and there is no `Liquid` filter for the parent as there is with the `ListPart`.

#### AutoroutePart settings

Settings on the `AutoroutePart` allow the site administrator to control how _container and contained_ routing is enabled for a user.

##### Allow route contained items

Enable this on a `container` content type definition, i.e. the parent, to allow a user to turn on routing for _contained_, i.e. child, content items.

##### Manage contained item routes

Enable this on a `contained` content type definition, i.e. the child, to allow the `AutoroutePart` to configure individual control of routing for these content items.

##### Allow absolute path

Enable `AllowAbsolutePath` to allow a user to set a path as absolute.

By default, _container_ routing will build a URL relative to the _container_ route.

##### Allow disabled

Enable this option to allow content editors to disable route generation.

Use this option when you have a _container_ with two `BagParts` and routing should only be enabled for one.

#### AutoroutePart content item editor

##### Disabled

Content editors can select to disable route generation for a particular _contained_ content item.

##### Route contained items

When editing the content item select `Route Contained Items` on the _container_ content item to turn on routing for the _contained_ content items.

##### Absolute

When selected forces the route from relative to absolute.

:::note

When you configure _container routing_ for a `BagPart` you will want to change the default display type of the part to `Summary` and create `Summary` and `Detail` templates, for use when the item is displayed within its _container_ and when it is displayed in detail via a route.

:::

## Videos

This video gives content items friendly URLs with Autoroute.

<!-- video:autoroute-urls -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/9mH6pyzOCw8" title="Autoroute: Friendly URLs for Your Content Items" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video generates URLs from a Liquid pattern with Autoroute.

<!-- video:autoroute-patterns -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/qJ_2eVT852Y" title="Autoroute Patterns: Generate URLs With Liquid" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video chooses what your site shows first: the home page.

<!-- video:home-route -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/8Qm1voUuZW8" title="Home Page: Choose What Your Site Shows First" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video builds a blog with posts, categories, tags and a menu.

<!-- video:build-a-blog -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/Wu3KvCqOhkQ" title="Build a Blog: Posts, Categories, Tags and a Menu" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
