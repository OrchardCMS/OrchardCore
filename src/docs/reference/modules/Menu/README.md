# Menu (`OrchardCore.Menu`)

The **Menus** admin navigation item is available to users who can list `Menu` content items. The `Edit_Menu` content-type permission also grants `ManageMenu`, allowing users who can edit menus to manage their menu items.

## Rendering Menus

Menus can be rendered in your theme using either Razor tag helpers or Liquid. This section describes how to render a menu on the frontend of your site.

Link menu items and HTML menu items validate their URLs when rendered, including items created through APIs or imported from older content. Unsafe URLs, such as `javascript:` links, are replaced with an empty URL on a rendering-only copy; the stored content item is not changed. The `url` and `html` fields of the menu items in GraphQL follow the same rules.

### Razor Tag Helper

In Razor views, you can use the `<menu>` tag helper to render a menu:

```html
<menu alias="alias:main-menu" cache-id="main-menu" cache-fixed-duration="00:05:00" cache-tag="alias:main-menu" />
```

#### Tag Helper Attributes

| Attribute                | Description                                                                  |
|--------------------------|------------------------------------------------------------------------------|
| `alias`                  | The alias of the menu to render (e.g., `alias:main-menu`).                   |
| `cache-id`               | Optional. A unique identifier for caching the menu output.                   |
| `cache-context`          | Optional. Cache contexts to vary the cached output (e.g., `user.roles`).     |
| `cache-tag`              | Optional. Tags to associate with the cached entry for invalidation purposes. |
| `cache-fixed-duration`   | Optional. Fixed duration for caching (e.g., `00:05:00` for 5 minutes).       |
| `cache-sliding-duration` | Optional. Sliding expiration duration for caching.                           |

#### Example with Cache Context

```html
<menu alias="alias:main-menu" cache-id="main-menu" cache-fixed-duration="00:05:00" cache-tag="alias:main-menu" cache-context="user.roles" />
```

This example caches the menu for 5 minutes and varies the cache based on the user's roles, so authenticated users with different roles can see different menu items.

### Liquid

In Liquid templates, you can use the `shape` tag to render a menu:

```liquid
{% shape "menu", alias: "alias:main-menu", cache_id: "main-menu", cache_fixed_duration: "00:05:00", cache_tag: "alias:main-menu" %}
```

#### Liquid Parameters

| Parameter                | Description                                                                  |
|--------------------------|------------------------------------------------------------------------------|
| `alias`                  | The alias of the menu to render (e.g., `alias:main-menu`).                   |
| `cache_id`               | Optional. A unique identifier for caching the menu output.                   |
| `cache_context`          | Optional. Cache contexts to vary the cached output (e.g., `user.roles`).     |
| `cache_tag`              | Optional. Tags to associate with the cached entry for invalidation purposes. |
| `cache_fixed_duration`   | Optional. Fixed duration for caching (e.g., `00:05:00` for 5 minutes).       |
| `cache_sliding_duration` | Optional. Sliding expiration duration for caching.                           |

#### Example with Cache Context

```liquid
{% shape "menu", alias: "alias:main-menu", cache_id: "main-menu", cache_fixed_duration: "00:05:00", cache_tag: "alias:main-menu", cache_context: "user.roles" %}
```

This example caches the menu for 5 minutes and varies the cache based on the user's roles.

## Shapes

### `Menu`

The `Menu` shape is used to render a Menu.

| Property               | Description                                                                           |
|------------------------|---------------------------------------------------------------------------------------|
| `Model.ContentItemId`  | If defined, contains the content item identifier of the menu to render.               |
| `Model.Items`          | The list of menu items shapes for the menu. These are shapes of type `MenuItem`.      |
| `Model.Differentiator` | If defined, contains the formatted name of the menu (title). For instance `MainMenu`. |

#### Menu Alternates

| Definition               | Template         | Filename               |
|--------------------------|------------------|------------------------|
| `Menu__[Differentiator]` | `Menu__MainMenu` | `Menu-MainMenu.cshtml` |

#### Menu Example

=== "Liquid"

    ``` liquid
    <nav>
        <ul class="nav navbar-nav {{ Model.Classes | join: " " }}">
            {% for item in Model.Items %}
                {{ item | shape_render }}
            {% endfor %}
        </ul>
    </nav>
    ```

=== "Razor"

    ``` html
    @{
        TagBuilder tag = Tag(Model, "ul");
        tag.AddCssClass("nav navbar-nav");

        foreach (var item in Model.Items)
        {
            tag.InnerHtml.AppendHtml(await DisplayAsync(item));
        }
    }

    @tag
    ```

### `MenuItem`

The `MenuItem` shape is used to render a menu item.

| Property               | Description                                                                   |
|------------------------|-------------------------------------------------------------------------------|
| `Model.Menu`           | The `Menu` shape owning this item.                                            |
| `Model.ContentItem`    | The content item representing this menu item.                                 |
| `Model.Level`          | The level of the menu item. `0` for top level menu items.                     |
| `Model.Items`          | The list of sub menu items shapes. These are shapes of type `MenuItem`.       |
| `Model.Differentiator` | If defined, contains the formatted name of the menu. For instance `MainMenu`. |

#### MenuItem Alternates

| Definition                                            | Template                                     | Filename                                        |
|-------------------------------------------------------|----------------------------------------------|-------------------------------------------------|
| `MenuItem__level__[level]`                            | `MenuItem__level__2`                         | `MenuItem-level-2.cshtml`                       |
| `MenuItem__[ContentType]`                             | `MenuItem__HtmlMenuItem`                     | `MenuItem-HtmlMenuItem.cshtml`                  |
| `MenuItem__[ContentType]__level__[level]`             | `MenuItem__HtmlMenuItem__level__2`           | `MenuItem-HtmlMenuItem-level-2.cshtml`          |
| `MenuItem__[MenuName]`                                | `MenuItem__MainMenu`                         | `MenuItem-MainMenu.cshtml`                      |
| `MenuItem__[MenuName]__level__[level]`                | `MenuItem__MainMenu__level__2`               | `MenuItem-MainMenu-level-2.cshtml`              |
| `MenuItem__[MenuName]__[ContentType]`                 | `MenuItem__MainMenu__HtmlMenuItem`           | `MenuItem-MainMenu-HtmlMenuItem.cshtml`         |
| `MenuItem__[MenuName]__[ContentType]__level__[level]` | `MenuItem__MainMenu__HtmlMenuItem__level__2` | `MenuItem-MainMenu-HtmlMenuItem-level-2.cshtml` |

#### MenuItem Example

=== "Liquid"

    ``` liquid
    <li class="nav-item{% if Model.HasItems %} dropdown{% endif %}">
        {% shape_clear_alternates Model %}
        {% shape_type Model "MenuItemLink" %}
        {{ Model | shape_render }}
        {% if Model.HasItems %}
        <div class="dropdown-menu">
            {% for item in Model.Items %}
            {{ item | shape_render }}
            {% endfor %}
        </div>
        {% endif %}
    </li>
    ```

=== "Razor"

    ``` html
    @{
        TagBuilder tag = Tag(Model, "li");

        if ((bool)Model.HasItems)
        {
            tag.AddCssClass("dropdown");
        }

        // Morphing the shape to keep Model untouched
        Model.Metadata.Alternates.Clear();
        Model.Metadata.Type = "MenuItemLink";

        tag.InnerHtml.AppendHtml(await DisplayAsync(Model));

        if ((bool)(Model.HasItems))
        {
            TagBuilder parentTag = Tag(Model, "div");
            parentTag.AddCssClass("dropdown-menu");

            foreach (var item in Model.Items)
            {
                item.ParentTag = parentTag;
                parentTag.InnerHtml.AppendHtml(await DisplayAsync(item));
            }

            tag.InnerHtml.AppendHtml(parentTag);
        }
    }

    @tag
    ```

### `MenuItemLink`

The `MenuItemLink` shape is used to render a menu item link.
This shape is created by morphing a `MenuItem` shape into a `MenuItemLink`. Hence all the properties
available on the `MenuItem` shape are still available.

| Property               | Description                                                                   |
|------------------------|-------------------------------------------------------------------------------|
| `Model.Menu`           | The `Menu` shape owning this item.                                            |
| `Model.ContentItem`    | The content item representing this menu item.                                 |
| `Model.Level`          | The level of the menu item. `0` for top level menu items.                     |
| `Model.Items`          | The list of sub menu items shapes. These are shapes of type `MenuItem`.       |
| `Model.Differentiator` | If defined, contains the formatted name of the menu. For instance `MainMenu`. |

#### `MenuItemLink` Alternates

| Definition                                                | Template                                         | Filename                                            |
|-----------------------------------------------------------|--------------------------------------------------|-----------------------------------------------------|
| `MenuItemLink__level__[level]`                            | `MenuItemLink__level__2`                         | `MenuItemLink-level-2.cshtml`                       |
| `MenuItemLink__[ContentType]`                             | `MenuItemLink__HtmlMenuItem`                     | `MenuItemLink-HtmlMenuItem.cshtml`                  |
| `MenuItemLink__[ContentType]__level__[level]`             | `MenuItemLink__HtmlMenuItem__level__2`           | `MenuItemLink-HtmlMenuItem-level-2.cshtml`          |
| `MenuItemLink__[MenuName]`                                | `MenuItemLink__MainMenu`                         | `MenuItemLink-MainMenu.cshtml`                      |
| `MenuItemLink__[MenuName]__level__[level]`                | `MenuItemLink__MainMenu__level__2`               | `MenuItemLink-MainMenu-level-2.cshtml`              |
| `MenuItemLink__[MenuName]__[ContentType]`                 | `MenuItemLink__MainMenu__HtmlMenuItem`           | `MenuItemLink-MainMenu-HtmlMenuItem.cshtml`         |
| `MenuItemLink__[MenuName]__[ContentType]__level__[level]` | `MenuItemLink__MainMenu__HtmlMenuItem__level__2` | `MenuItemLink-MainMenu-HtmlMenuItem-level-2.cshtml` |

#### `MenuItemLink` Example

=== "Liquid"

    ``` liquid
    {% assign link = Model.ContentItem.Content.LinkMenuItemPart %}

    {% if Model.HasItems %}
        <a href="{{ link.Url | href }}" class="nav-link dropdown-toggle">{{ link.Name }}<b class="caret"></b></a>
    {% else %}
        <a href="{{ link.Url | href }}" class="nav-link">{{ link.Name }}</a>
    {% endif %}
    ```

=== "Razor"

    ``` html
    @using OrchardCore.ContentManagement

    @{
        ContentItem contentItem = Model.ContentItem;
        var link = contentItem.Content["LinkMenuItemPart"];
    }

    if ((bool)(Model.HasItems))
    {
        <a class="nav-link dropdown-toggle" data-bs-toggle="dropdown" href="@Url.Content((string)link.Url)">@link.Name<b class="caret"></b></a>
    }
    else
    {
        <a class="nav-link" href="@Url.Content((string)link.Url)">@link.Name</a>
    }
    ```

## Editing menu items

A menu item is not a content item of its own: it is stored in the content of its menu. Its editor saves it in the menu with a **Save menu item** button, and the menu is published from the menu editor, with its **Publish** button. Saving a menu item of a draftable menu saves a draft of the menu, so the change isn't visible on the site until the menu is published. When the menu has unpublished changes, the editor of a menu item shows a warning saying so.

The actions of the editor of a menu item are rendered by the `MenuItemEditorActions` shape, which replaces the actions of a content item, such as **Publish** or **Delete**. Override `MenuItemEditorActions.cshtml` to change them.

## Menu item identifiers

The menu editor finds a menu item by its `ContentItemId`, so every menu item needs one that is unique in its menu. A menu item without one cannot be edited or deleted: **Edit** and **Delete** return _Not Found_. Menu items in a recipe must set `ContentItemId`, for example to `"[js: uuid()]"`.

## Mark active item in a menu

Some times you need to set a menu item as active if it is the currently displayed one.
Because menus are cached, this must be done from javascript. OrchardCore.Menu module provides a script to help you with that.

``` javascript
function activateLinks(options,cb)
```

| Parameter                                            | Description                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   |
|------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `options: {class:'active',selector:null,traverse:0}` | Use `class` to define what class you want to add to the parent of the anchor tag that has the current url as href. If you want to apply it to a child, set the `selector` property. Use the `traverse` to a positive number in order to seek a less specific url in the menu tree then the currently displayed on. ex. If you have a link to '/todo-items' in menu and you have navigated to '/todo-items/Create', it will try to find the item with traverse item less segments in the menu and activate it. |
| `cb: function( items )`                              | If it finds an active item, the call back is hit for extra configuration. ex. Expand a menu item if the active one is nested.                                                                                                                                                                                                                                                                                                                                                                                 |

### `activateLinks` usage in `Layout` file

=== "Liquid"

    ``` liquid
    ...
    {% script at:"Foot", src:"~/OrchardCore.Menu/Scripts/activate-links.min.js", debug_src:"~/OrchardCore.Menu/Scripts/activate-links.js" %}
    ...
        <resources type="Footer" />
    ...
        <script>
            (function ($) {
                $('#mainNav').activateLinks({ selector: 'a', traverse: 2 }, function (items) {
                    var parents = $(items).closest(".has-treeview")
                    parents.addClass('menu-open');
                });
            })(jQuery);
        </script>
    ...
    ```

=== "Razor"

    ``` html
    ...
    <script at="Foot" asp-src="~/OrchardCore.Menu/Scripts/activate-links.min.js" debug-src="~/OrchardCore.Menu/Scripts/activate-links.js"></script>
    ...
    <resources type="Footer" />
    ...
    <script>
        (function ($) {
            $('#mainNav').activateLinks({ selector: 'a', traverse: 2 }, function (items) {
                var parents = $(items).closest(".has-treeview")
                parents.addClass('menu-open');
            });
        })(jQuery);
    </script>
    ...
    ```

## CREDITS

### nestedSortable jQuery plugin

<https://github.com/ilikenwf/nestedSortable>  
License: MIT

## Videos

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/mOhbqHKd_CI" title="YouTube video player" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/R_Z6gPoAfHE" title="YouTube video player" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video builds the navigation of a site with menus.

<!-- video:menus-overview -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/cXMmkEd_-SA" title="Menus: Build the Navigation of Your Site" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video goes through the menu item types: links, content items, HTML and items shown only to some people.

<!-- video:menus-item-types -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/1JPj2SdNV0c" title="Menu Items: Links, Content Items, HTML and Permissions" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video renders menus, breadcrumbs and pagers in a theme.

<!-- video:navigation-in-themes -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/AVmhUepSEgQ" title="Navigation in Themes: Render Menus, Breadcrumbs and Pagers" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video builds a blog with posts, categories, tags and a menu.

<!-- video:build-a-blog -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/Wu3KvCqOhkQ" title="Build a Blog: Posts, Categories, Tags and a Menu" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video builds a company website with the Agency theme.

<!-- video:build-a-company-website -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/8z2sq65-xWs" title="Build a Company Website With the Agency Theme" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
