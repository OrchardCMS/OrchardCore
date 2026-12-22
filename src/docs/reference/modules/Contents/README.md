# Contents (`OrchardCore.Contents`)

This module provides Content Management services.

## API reference

See the [Content items management API](../../api/content-items/README.md) for OpenAPI operations that create, update, validate, publish, render, list, and delete content items.
## Content Quick Navigation

Enable **Content Quick Navigation** (`OrchardCore.Contents.QuickNavigation`) from **Tools → Features** to add recently updated content items to the [admin quick navigation palette](../Admin/README.md#quick-navigation). This feature is opt-in and depends on `OrchardCore.Contents` and `OrchardCore.Admin`.

The `ContentItemNavigationSource` contributes the **50 most recently updated content items** by default. Each destination uses the item's full display text and opens its **Edit** view. Only items that the current user can edit are displayed, using the same content-item authorization as the edit page.

Configure **Recent content items in quick navigation** under **Settings → Admin**. The count must be at least 1 and defaults to 50. This field appears only while the feature is enabled and requires the **Manage admin settings** permission. Quick navigation itself must also be enabled in the Admin settings.

The source queries the latest content item versions, ordered by `ModifiedUtc` descending and then by content item ID for consistent ordering. This includes drafts and unpublished items, but not removed items or older versions. The limit is applied before filtering out items the user cannot edit or whose display text is empty, so fewer destinations may be displayed. Content translations remain separate content items with their own display text; the **Content** breadcrumb is localized for the current UI culture.

The source queries recent items and refreshes its contribution on each palette load rather than caching content objects or rendered results. Updates, removals, permission changes, and count changes are reflected on the next palette open. The JSON response is not cached by the browser, and the source performs no queries when the feature is disabled.

The count can also be configured through a `settings` recipe step:

```json
{
  "name": "settings",
  "ContentQuickNavigationSettings": {
    "MaxItems": 50
  }
}
```

## Content Life Cycle

The content life cycle is managed through different content item versions. In Orchard Core, the content item could be:

- **Draft**: A version that is being worked on but has not yet been published or saved as the latest version.
- **Published**: The version that is currently live on the website and visible to visitors.
- **Unpublished**: A version that has been removed from public view but is still stored in the system (`Draft`).
- **Removed**: A version that has been marked for removal from the system. It is invisible to both visitors and administrators but still exists in the database. Can be accessed and restored via the [Audit Trail module](../AuditTrail/README.md).
- **Cloned**: A copy of an existing content item that can be modified independently (`Draft`).
- **Scheduled**: A version that is set to be archived or published at a future date and time. For more information refer to [Archive Later Module](../ArchiveLater/README.md) and [Publish Later Module](../PublishLater/README.md).

The `Latest` version refers to the most recent version of the content item, which may include unpublished changes.

!!! note
    `IContentManager.PublishAsync()` only raises the publishing events if the content item is a draft.

## CommonPart

Attach this part to your content items to edit the common properties like `CreatedUtc` and `Owner` of a `ContentItem`.

The following properties are available on `CommonPart`:

| Name          | Type       | Description                            |
|---------------|------------|----------------------------------------|
| `CreatedUtc`  | `DateTime` | The HTML content in the body.          |
| `Owner`       | `string`   | The HTML content in the body.          |
| `Content`     |            | The raw content of the part.           |
| `ContentItem` |            | The content item containing this part. |

## Liquid

You can access content items from liquid views and templates by using the `Content` property.  
By default, you can retrieve content by alias or content item ID.  
Other modules (such as `Alias` and `Autoroute`) allow you to retrieve content by other identifiers.

### Loading from a handle

```liquid
{% assign my_content = Content["alias:main-menu"] %}
```

Handles can be in various forms, like when using Autoroute, with the `slug` prefix.

```liquid
{% assign my_content = Content["slug:my-blog/my-blog-post"] %}
```

> Handles are provided by implementing `IContentHandleProvider`.

### Loading the latest version of a content item

You can use the `Latest` property to retrieve the latest version of a content item (whether that's the published version or the latest draft version) by alias:

```liquid
{% assign my_content = Content.Latest["alias:main-menu"] %}
```

### Loading from a content item id

```liquid
{% assign my_content = Content.ContentItemId["417qsjrgv97e74wvp149h4da53"] %}
```

When a list of content item ids is available, the `content_item_id` filter should be preferred:

```liquid
{% assign posts = postIds | content_item_id %}
```

### Loading from a content item version id

```liquid
{% assign my_content = Content.ContentItemVersionId["49gq8g6zndfc736x0az3zsp4w3"] %}
```

### Rendering a content item from a handle

```liquid
{% contentitem handle:"alias:test", display_type="Summary" %}
```

The default display type is "Detail" when none is specified.
An optional `alternate` argument can be specified.

### Logging to the browser console

The `console_log` liquid filter can be used to dump data from well known properties, or objects serializable to json, to the browser console.

```liquid
{{ Model.Content | console_log }}
```

```liquid
{{ Model.ContentItem | console_log }}
```

Well known properties include

- Strings
- JTokens
- Content Items (from the `Model.ContentItem` property)
- Shapes (from the `Model.Content` property)
- Objects that can serialize to json.

!!! note
    To log shapes call `{{ Model.Content | console_log }}` after calling `{{ Model.Content | shape_render }}`
    This will allow the shape to execute, and populate the alternates for any child shapes.

## Razor Helper

The following methods are available from the Razor helper.

| Method                           | Parameters                                                | Description                                                                                   |
|----------------------------------|-----------------------------------------------------------|-----------------------------------------------------------------------------------------------|
| `GetContentItemIdByHandleAsync`  | `string name`                                             | Returns the content item id from its handle. Ex: `alias:carousel`, `slug:myblog/my-blog-post` |
| `GetContentItemByHandleAsync`    | `string handle, bool latest = false`                      | Loads a content item from its handle, seeking the latest version or not.                      |
| `GetContentItemByIdAsync`        | `string contentItemId, bool latest = false`               | Loads a content item from its id, seeking the latest version or not.                          |
| `GetContentItemsByIdAsync`       | `IEnumerable<string> contentItemIds, bool latest = false` | Loads a list of content items by ids, seeking the latest version or not.                      |
| `GetContentItemByVersionIdAsync` | `string contentItemVersionId`                             | Loads a content item from its version id.                                                     |
| `ConsoleLog`                     | `object content`                                          | Logs content to the browser console                                                           |

> The Razor Helper is accessible on the `Orchard` property if the view is using Orchard Core's Razor base class, or by injecting `OrchardCore.IOrchardHelper` in all other cases.

### Razor console log

The `ConsoleLog` extension method can be used to dump data from well known properties, or objects serializable to json, to the browser console.

`@Orchard.ConsoleLog(Model.Content as object)` noting that we cast to an object, as extension methods do not support dynamic dispatching.

`@Orchard.ConsoleLog(Model.ContentItem as object)` noting that we cast to an object, as extension methods do not support dynamic dispatching.

Well known properties include

- Strings
- JTokens
- Content Items (from the `Model.ContentItem` property)
- Shapes (from the `Model.Content` property)
- Objects that can serialize to json.

!!! note
    To log shapes call `@Orchard.ConsoleLog(Model.Content as object)` after calling `@await DisplayAsync(Model.Content)`
    This will allow the shape to execute, and populate the alternates for any child shapes.

## Contents Module RESTful Web API

The `OrchardCore.Contents` module provides RESTful API endpoints via [`minimal API`](https://github.com/OrchardCMS/OrchardCore/tree/main/src/OrchardCore.Modules/OrchardCore.Contents/Endpoints/Api) featuring endpoints to manage _content items_. These endpoints allow for operations such as retrieving, creating, updating, and deleting single content item instances. Access to these endpoints requires authentication and appropriate user role permissions.

### Useful modules and libraries

- We would suggest you read the docs about the [GraphQL module](../Apis.GraphQL/README.md), to be used for querying content items.
- There's a [Swagger module](https://github.com/OrchardCoreContrib/OrchardCoreContrib.Modules/blob/main/src/OrchardCoreContrib.Apis.Swagger/README.md) made by the community, that allows you to create APIs documentation using Swagger.
- Lombiq provide a [client library](https://github.com/Lombiq/Orchard-Core-API-Client) for communicating with the Orchard Core web APIs.

### Activating the "OpenId Authorization Server" and "OpenId Token Validation" Features, and setting User Roles

To utilize the Orchard Core Contents API endpoints, user accounts must authenticate using the OAuth 2 standard by activating and configuring the "OpenId Authorization Server" and "OpenId Token Validation" features. Detailed configuration steps can be found in the [OpenId Authorization Server documentation](https://docs.orchardcore.net/en/main/docs/reference/modules/OpenId/#authorization-server) and the [OpenId Token Validation documentation](https://docs.orchardcore.net/en/main/docs/reference/modules/OpenId/#token-validation).

It is usually better to **create a dedicated user for performing API calls**, maintain control over user rights, and easily activate/deactivate the API user. The `OrchardCore.OpenId` feature allows setting these user role permissions from "Roles → Edit (User)". Those are the available permissions:

- View and edit the OpenID Connect client settings
- View and edit the OpenID Connect server settings
- View and edit the OpenID Connect validation settings
- View, add, edit, and remove the OpenID Connect applications
- View, add, edit, and remove the OpenID Connect scopes

### Contents API Controller Endpoints

#### GET /api/content/{contentItemId}

##### Parameters

| Name          | Located in | Description                                 | Required | Schema |
|---------------|------------|---------------------------------------------|----------|--------|
| contentItemId | path       | The ID of the Content Item to be retrieved. | Yes      | string |

##### Responses

| Code | Description |
|------|-------------|
| 200  | Success     |

***

#### POST /api/content

Creates a content item, or updates the content item with the same `contentItemId`, and publishes it unless `draft` is `true`.

Creating a content item requires the permissions to edit and to publish it. Updating a content item requires the permission to edit it, the permission to publish it unless `draft` is `true`, and the permission to edit its owner when the payload changes the `owner`. A payload without an `owner` keeps the current one.

##### Parameters

| Name  | Located in | Description                                                         | Required | Schema  |
|-------|------------|---------------------------------------------------------------------|----------|---------|
|       | payload    | The content item model to be updated                                | Yes      | Json    |
| draft | query      | Saves a draft instead of publishing the content item (`false` by default). | No       | boolean |

##### Body payload example

```json
{
  "contentItem": "string",
  "id": 0,
  "contentItemId": "string",
  "contentItemVersionId": "string",
  "contentType": "string",
  "published": true,
  "latest": true,
  "modifiedUtc": "2024-03-14T11:40:20.331Z",
  "publishedUtc": "2024-03-14T11:40:20.331Z",
  "createdUtc": "2024-03-14T11:40:20.331Z",
  "owner": "string",
  "author": "string",
  "displayText": "string"
}
```

> This payload example model was obtained using the GraphiQL panel available in the Admin: **Tools → GraphiQL**. In this [video](https://www.youtube.com/watch?v=8SbW3TLNhF0) you can find an overview of how to use GraphiQL. 

##### Responses

| Code | Description |
|------|-------------|
| 200  | Success     |

***

#### DELETE /api/content/{contentItemId}

##### Parameters

| Name          | Located in | Description                               | Required | Schema |
|---------------|------------|-------------------------------------------|----------|--------|
| contentItemId | path       | The ID of the Content Item to be deleted. | Yes      | string |

##### Responses

| Code | Description                |
|------|----------------------------|
| 200  | Success, with the item     |
| 404  | The item doesn't exist     |

## GraphQL

The contents module provides a feature to provide GraphQL queries for content items.
For more information about how to send GraphQL queries, please refer to [this section](../Apis.GraphQL/README.md).

### Content Type Queries

You can use content queries to fetch either a single content item, or a list of content items for a certain content type.

Here, we use the `blogPost` query to fetch a list of `BlogPost` content items. In the response, we include only the `contentItemId` and `displayText` of each `BlogPost` content item:

```graphql
query {
  blogPost {
    contentItemId
    displayText
  }
}
```

We can also query a specific `BlogPost` content item using the `blogPost` query. Note that we're using the `where` argument to select the content item:

```graphql
query {
  blogPost(where: {
    contentItemId: "417qsjrgv97e74wvp149h4da53"
  }) {
    contentItemId
    displayText
    publishedUtc
  }
}
```

### Available fields

These fields are available at the content item level:

| Property               |
|------------------------|
| `contentItemId`        |
| `contentItemVersionId` |
| `contentType`          |
| `displayText`          |
| `published`            |
| `latest`               |
| `modifiedUtc`          |
| `publishedUtc`         |
| `createdUtc`           |
| `owner`                |
| `author`               |

In addition, all the content parts can also be retrieved like this:

```graphql
{
  blogPost {
    displayText
    autoroutePart {
      path
    }
  }
}
```

### Query arguments

Different types of query arguments can be composed to filter the results:

- Ordering: Sorting content items by any field value using `orderBy`
- Filtering: Selecting content items in a query by scalar or relational filters using `where`
- Pagination: Slicing content items in a query using `first` and `skip`

#### Ordering

When querying all content items of a type you can supply the `orderBy` argument for every scalar field of the type: `orderBy: { <field>: ASC }` or  `orderBy: { <field>: DESC }`.

Order the list of all `BlogPost` content items ascending by `displayText`:

```graphql
query {
  blogPost(orderBy: { displayText: ASC }) {
    contentItemId
    displayText
    publishedUtc
  }
}
```

Order the list of all `BlogPost` content items descending by `publishedUtc` and then ascending by `displayText`:

```graphql
query {
  blogPost(orderBy: { publishedUtc: DESC, displayText: ASC  }) {
    contentItemId
    displayText
    publishedUtc
  }
}
```

The field you are ordering by does not have to be selected in the actual query.

It's also not currently possible to order responses by their parts or custom fields.

#### Filtering

When querying all content items of a type you can supply different parameters to the where argument to constrain the data in the response according to your requirements.
The available options depend on the scalar and part fields defined on the type in question.

##### Single Filters

If you supply exactly one parameter to the `where` argument, the query response will only contain content items that adhere to this constraint.  
Multiple filters can be combined using `AND` and/or `OR`, see [below](#arbitrary-combination-of-filters-with-and-or-and-not) for more details.

##### Filtering by a publication status

By default only the published content items are returned. You can select either `DRAFT`, `LATEST` or `ALL` versions of a content item.

```graphql
query {
  blogPost(status: DRAFT) {
    contentItemId
    displayText
    publishedUtc
  }
}
```

##### Filtering by a concrete value

The easiest way to filter a query response is by supplying a concrete value for a certain field to filter by.

Query all `BlogPost` content items with a specific display text:

```graphql
query {
  blogPost(where: {
    displayText: "About"
  }) {
    contentItemId
  }
}
```

##### Advanced filter criteria

Depending on the type of the field you want to filter by, you have access to different advanced criteria you can use to filter your query response.

Query all `BlogPost` content items whose `displayText` is in a given list of strings:

```graphql
query {
  blogPost(where: {
    displayText_in: ["My biggest Adventure", "My latest Hobbies"]
  }) {
    contentItemId
    displayText
    publishedUtc
  }
}
```

Query all `BlogPost` content items whose creation date is less than a specific date:

```graphql
query {
  blogPost(where: {
    createdUtc_lt: "2011-11-13T07:45:00"
  }) {
    contentItemId
    displayText
    publishedUtc
  }
}
```

##### Content Part Filters

For content parts, you can define conditions on the part by nesting the according argument in `where`.

Query all `BlogPost` content items where the `autoroutePart` has a specific value in its `path`:

```graphql
query {
  blogPost(where: {
    autoroutePart {
      path_contains: "/about"
    }
  }) {
    contentItemId
    displayText
    publishedUtc
  }
}
```

##### Combining Multiple Filters

You can use the filter combinators `OR`, `AND` and `NOT` to create an arbitrary logical combination of filter conditions:

For an `AND`-filter to evaluate to `true`, all of the nested conditions have to be `true`.
For an `OR`-filter to evaluate to `true`, at least one of the nested conditions has to be `true`.
For a `NOT`-filter to evaluate to `true`, all of the nested conditions have to be `false`.
Using `OR`, `AND` and `NOT`

Let's start with an easy example:

Query all `BlogPost` content items that are created in `2018` and whose `displayText` is in a given list of strings:

```graphql
query {
  blogPost(where: {
    AND: {
      displayText_in: ["My biggest Adventure", "My latest Hobbies"]
    }, {
      publishedUtc_gt: "2018"
    }
  }) {
    contentItemId
    displayText
    publishedUtc
  }
}
```

##### Arbitrary combination of filters with `AND`, `OR` and `NOT`

You can combine and even nest the filter combinators `AND`, `OR` and `NOT` to create arbitrary logical combinations of filter conditions.

Query all `BlogPost` content items that are created in `2018` and whose `displayText` is in a given list of strings, or have the specific `contentItemId` we supply:

```graphql
query {
  blogPost(where: {
    OR: {
      AND: {
        displayText_in: ["My biggest Adventure", "My latest Hobbies"],
        publishedUtc_gt: "2018"
      },

      contentItemId: "417qsjrgv97e74wvp149h4da53"
    }
  }) {
    contentItemId
    displayText
    publishedUtc
  }
}
```

Notice how we nest the `AND` combinator inside the `OR` combinator.

#### Pagination

When querying all content items of a specific content type, you can supply arguments that allow you to paginate the query response.

##### Limiting the number of results

To limit the number of results, use `first`.

##### Skipping elements with skip

To skip a number of results, use `skip`.

##### Examples

Query the first 3 content items:

```graphql
query {
  posts(first: 3) {
    contentItemId
    displayText
    publishedUtc
  }
}
```

Query the content items from position 6 to position 10:

```graphql
query {
  posts(
    first: 5
    skip: 5
  ) {
    contentItemId
    displayText
    publishedUtc
  }
}
```

## List Content Types by Stereotype

Starting with version 1.7, the Contents admin UI provides a way to manage content items of content types that share the same Stereotype.

For example, lets say we want list all content items of a content types that use `Test` stereotype. To do that, add an admin menu item that directs the user to `/Admin/Contents/ContentItems?stereotype=Test`. Adding `stereotype=Test` to the URL will render the UI using any content type that has `Test` as it's stereotype.

## Full-Text Search for Admin UI

Starting with version 1.7, a new options have been introduced to enable control over the behavior of the full-text search in the administration user interface for content items.

For instance, consider a content type called `Product.` Currently, when a user performs a search, the default behavior is to check if the search terms are present in the `DisplayText` column of the `ContentItemIndex` for the content item. However, what if a user wants to search for a product using its serial number, which is not part of the `DisplayText` field?

With the newly added options, we can now allow searching for products based on either the display text or the serial number. To modify the default behavior, two steps need to be taken:

 1. Implement `IContentsAdminListFilterProvider` interface by defining a custom lookup logic. For example:

    ```csharp
    public class ProductContentsAdminListFilterProvider : IContentsAdminListFilterProvider
    {
        public void Build(QueryEngineBuilder<ContentItem> builder)
        {
            builder
                .WithNamedTerm("producttext", builder => builder
                    .ManyCondition(
                        (val, query) => query.Any(
                            (q) => q.With<ContentItemIndex>(i => i.DisplayText != null && i.DisplayText.Contains(val)),
                            (q) => q.With<ProductIndex>(i => i.SerialNumber != null && i.SerialNumber.Contains(val))
                        ),
                        (val, query) => query.All(
                            (q) => q.With<ContentItemIndex>(i => i.DisplayText == null || i.DisplayText.NotContains(val)),
                            (q) => q.With<ProductIndex>(i => i.SerialNumber == null || i.SerialNumber.NotContains(val))
                        )
                    )
                );
        }
    }
    ```

 2. Register the custom default term name as a search option by adding it to the `ContentsAdminListFilterOptions.` For example:

    ```csharp
    services.Configure<ContentsAdminListFilterOptions>(options =>
    {
        options.DefaultTermNames.Add("Product", "producttext");
    });
    ```

Now, when a user searches for a product's serial number in the administration UI, we will utilize the `producttext` filter instead of the default `text` filter to perform the search.

The `UseExactMatch` option in the `ContentsAdminListFilterOptions` class modifies the default search behavior by enclosing searched terms within quotation marks, creating an exact match search by default, this unless if the search text explicitly uses 'OR' or 'AND' operators.

## Filters and Duplicate Items in the Admin UI

`ContentItemIndex` has a single record per content item version, which its index provider declares with YesSql's `SingleRecordPerDocument()`. A query that only joins indexes declaring it doesn't need to remove the content items it would return several times, so it doesn't group its matches by document. The content items admin list, sorted by modified date as it is by default, then reads the matches in the order of the `IDX_ContentItemIndex_ModifiedUtc` or `IDX_ContentItemIndex_ContentType_ModifiedUtc` index, and stops as soon as the page is full. `ContainedPartIndex` and `LocalizedContentItemIndex` have the same declaration, so filtering the list on a list or a culture keeps it.

A search text keeps the grouping, with YesSql's `NoIndexOptimizations()`: a text can't seek, and without it the database could walk the index of the order looking for the few items containing the text, all of it when none does. The content pickers do the same when searching.

An index can have several records per document, for example `TaxonomyIndex` has one per term. When a filter joins such an index, or any index that doesn't declare a single record per document, YesSql groups the matches by document to return each content item once, and a page reads every match.

A filter that joins an index of your own keeps the list from stopping early, unless its index provider declares a single record per document:

```csharp
public sealed class ProductIndexProvider : IndexProvider<ContentItem>
{
    public override void Describe(DescribeContext<ContentItem> context)
    {
        context.For<ProductIndex>()
            .ExclusiveToDocumentType()
            .SingleRecordPerDocument()
            .Map(contentItem => contentItem.TryGet<ProductPart>(out var part)
                ? new ProductIndex { SerialNumber = part.SerialNumber }
                : null);
    }
}
```

Saving a document whose map returns several records then throws. `ExclusiveToDocumentType()` declares that only content items have records in the index, so that the count of the list reads the index tables without joining the `Document` table. Both declarations change every query on the index, not only the admin list, and YesSql can't verify the records that are already in the table. See the YesSql documentation of these methods before adding them to an existing index.

## Documenting Filters in the Admin UI

The content items admin list has a **Filters** dropdown next to the search box. Its **Filter syntax** entry opens the **Available filters** dialog, which lists every filter a user can type into the search box (`text:`, `type:`, `status:`, `sort:`, …) as a compact grid of cards.

Each card is a shape rendered with the `Thumbnail` display type of the `ContentOptionsViewModel`. The cards are provided by display drivers, so a module can add its own card without replacing any existing view. This only documents a filter for the end user; the filter itself still has to be implemented with an `IContentsAdminListFilterProvider` (see [Full-Text Search for Admin UI](#full-text-search-for-admin-ui) above).

### Registering a filter card

Implement a `DisplayDriver<ContentOptionsViewModel>` and return a `View` result placed in the `Content` zone of the `Thumbnail` display type. The position after `Content:` controls the order the card appears in.

```csharp
public sealed class ProductContentsAdminListDisplayDriver : DisplayDriver<ContentOptionsViewModel>
{
    public override IDisplayResult Display(ContentOptionsViewModel model, BuildDisplayContext context)
    {
        // The first argument is the shape type; the second is the display type/position.
        return View("ContentsAdminFilters_Thumbnail__Product", model)
            .Location("Thumbnail", "Content:35");
    }
}
```

Register the driver in your module's `Startup`:

```csharp
services.AddDisplayDriver<ContentOptionsViewModel, ProductContentsAdminListDisplayDriver>();
```

### The card template

The shape name `ContentsAdminFilters_Thumbnail__Product` resolves to a Razor view named `ContentsAdminFilters-Product.Thumbnail.cshtml` placed under `Views/Items/`. Each card is automatically wrapped in a Bootstrap card and laid out in the responsive grid, so the template only supplies the card's inner content: a title with its capability icons on the first line, the filter token below it, and a short description.

```html
@model ShapeViewModel<ContentOptionsViewModel>
@{
    var term = Model.Value.FilterResult.FirstOrDefault(x => x.TermName == "product");
}

<div class="d-flex justify-content-between align-items-center gap-2">
    <h6 class="card-title fw-semibold mb-0">@T["Product"]</h6>
    <span class="text-primary text-nowrap">
        <i class="fa-solid fa-sm fa-bars" title="@T["Supports logical operators and groups"]" aria-hidden="true"></i>
    </span>
</div>
<div class="mt-1"><code class="small text-nowrap">@(term?.ToString() ?? "product:...")</code></div>
<p class="card-text small text-body-secondary mt-1 mb-0">@T["Filters on a product serial number."]</p>
```

The capability icons next to the title summarize what the filter accepts. Use the same icons the built-in filters use so the shared legend at the bottom of the dialog stays accurate:

| Icon | Font Awesome class | Meaning |
|------|--------------------|---------|
| ✓ | `fa-check` | **Default** term &mdash; may be entered with or without the term name. |
| − | `fa-minus` | **Single** &mdash; accepts a single value. |
| ☰ | `fa-bars` | **Multiple** &mdash; supports logical operators (`AND`, `OR`, `NOT`) and groups. |

The same pattern is used by the [users admin list](../Users/README.md#documenting-filters-in-the-admin-ui) (`UserIndexOptions`) and the audit trail admin list (`AuditTrailIndexOptions`); provide a `DisplayDriver<UserIndexOptions>` or `DisplayDriver<AuditTrailIndexOptions>` and matching `UsersAdminFilters-*.Thumbnail.cshtml` / `AuditTrailAdminFilters-*.Thumbnail.cshtml` views to extend those dialogs.

## Content Version Pruning

The `Content Version Pruning` feature (`OrchardCore.Contents.VersionPruning`) provides a background task that periodically deletes old **archived** content item versions — versions that are neither the *latest* nor the *published* one. On sites that are edited often, every save or publish leaves the previous version behind in the database. Over time, these accumulate, growing the storage footprint and slowing version-history queries. Pruning keeps that history bounded.

The latest draft and the published version of an item are **never** deleted; only superseded (archived) versions are eligible.

### Settings

Enable the feature, then configure it under **Settings → Content version pruning** (requires the `Manage Content Version Pruning settings` permission, granted to the `Administrator` role by default).

| Setting                              | Default | Description                                                                                                                                  |
|--------------------------------------|---------|--------------------------------------------------------------------------------------------------------------------------------------------|
| **Disable**                          | `false` | Disables the pruning task while leaving the feature enabled.                                                                                |
| **Retention period (days)**          | `30`    | Archived versions whose `ModifiedUtc` is older than this many days are eligible for deletion.                                               |
| **Archived versions to keep per item** | `1`   | The number of most-recent archived versions always retained per content item, regardless of age. Set to `0` to disable this protection.     |
| **Content types to prune**           | *(none)*| The content types whose archived versions are pruned. When no type is selected, **nothing** is pruned.                                      |

### How it works

A background task — *Content Version Pruning Background Task* — runs on a daily schedule (`0 0 * * *`). It is **disabled by default**; enable it under **Tools → Background tasks** in addition to enabling the feature and selecting content types. When it runs, it:

1. Skips entirely if the **Disable** setting is on, or if no content types are selected.
2. Computes a retention threshold of `now - RetentionDays`.
3. For each selected content item, orders its archived versions newest-first by `ModifiedUtc` (versions with no `ModifiedUtc` sort last), always keeps the newest **Archived versions to keep** of them, and from the remainder deletes those modified before the threshold (or with no modification date).

Deletions are flushed in batches to keep the unit of work bounded, and a failure to delete one version is logged and skipped without aborting the run.

!!! warning
    Pruned versions are permanently removed from the database and cannot be restored. Choose a retention period and version-keep count that match your audit and rollback needs before enabling the task.

## Videos

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/j6xuupq9FYY" title="YouTube video player" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/wbTEUl_N0Lk" title="YouTube video player" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video takes a tour of the admin: its menu, its search and its main screens.

<!-- video:admin-tour -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/hQPLynQAPeY" title="The Admin: Find Your Way Around Orchard Core" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video creates, edits and publishes a content item.

<!-- video:contents-create-edit-publish -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/gQgMKIZpCNY" title="Content Items: Create, Edit and Publish" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video searches and filters the content items list, and acts on several items at once.

<!-- video:contents-list-search-filter -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/c6qgnS49bKQ" title="Content Items List: Search, Filter and Act on Many Items" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video shows how drafts and versions let you change content without changing the live page.

<!-- video:contents-drafts-versions -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/wy2nPHfp2qE" title="Drafts and Versions: Change Content Without Losing the Live Page" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video sets up Content Version Pruning to remove old versions automatically.

<!-- video:content-version-pruning -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/0c7PkSaO4Q4" title="Content Version Pruning: Remove Old Versions Automatically" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video sends an email when content is published.

<!-- video:workflows-send-email-on-publish -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/1VGSI2vwPqg" title="Workflows: Send an Email When Content Is Published" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video creates, updates and publishes content automatically with a workflow.

<!-- video:workflows-content-tasks -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/d8eJUVHGMHI" title="Workflows: Create, Update and Publish Content Automatically" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video sets content permissions by content type and by owner.

<!-- video:roles-content-permissions -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/dm2dLVWDg08" title="Content Permissions: By Content Type and by Owner" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video calls the Orchard Core API with the client credentials flow.

<!-- video:openid-client-credentials-api -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/zNSX-FCHeh4" title="Call the Orchard Core API With Client Credentials" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video exports content from the content list: download it, add it to a plan or send it.

<!-- video:deployment-content-actions -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/WifB7PNJ8v4" title="Export Content From the List: Download, Add to Plan, Send" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video reads and writes content items over HTTP with the content API.

<!-- video:content-rest-api -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/N9im9vzBmE8" title="Content API: Read and Write Content Items Over HTTP" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video builds a members area with registration, roles and members-only pages.

<!-- video:build-a-members-area -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/zkYk-F01wQg" title="Build a Members Area: Registration, Roles and Members-Only Pages" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>


## Remote content export

Enable `OrchardCore.Contents.Deployment.Download` to expose the admin download's
JSON format through OAuth, Pomi and MCP:

```sh
pomi content export <content-item-id>
pomi content export <content-item-id> --latest true
```

The HTTP endpoint is `GET api/content/{contentItemId}/export`, with an optional
`latest=true` query parameter. The default exports the published version. `latest` includes the current draft when
one exists. The operation requires `AccessRemoteManagement`, `Export`, and the same
per-item `EditContent` check as the admin download. Missing versions return 404;
denied content returns 403. Admin display/download and this endpoint use the same
lookup, authorization and serialization service. Save exported JSON in a private
file when it contains private content. Download JSON retains its existing local
metadata; recipe export removes the database document ID.

For portable packages, enable
`OrchardCore.Contents.Deployment.ExportContentToDeploymentTarget`, create a deployment
plan, and add its explicit selector:

```json
{
  "id": "selected-content",
  "type": "ExportContentToDeploymentTargetDeploymentStep",
  "values": {
    "contentItemIds": ["existing-content-id"],
    "latest": true
  }
}
```

Use `pomi deployment plans steps add <plan-id> --body-file selection.json`, then
`pomi deployment operations export --plan-id <plan-id> --request-id <request-id>`
for an owned downloadable artifact. Alternatively, configure a remote destination
and use `pomi deployment targets send <target-id> --plan-id <plan-id> --force`.
These paths use the same deployment source and selected content versions. The
receiving tenant must already have the needed content type definitions, or the plan
must also export those definitions.

The selector accepts 1–200 existing tenant content IDs and an optional `latest`
Boolean. Duplicates are removed in order. Invalid patches preserve the stored
selection. Queued exports use the initiating principal and fail if an item is denied
or the selected version is no longer available. They do not read an ambient admin
form. Existing admin plans with no explicit `contentItemIds` retain their form-based
single/bulk selection; running those plans without a selection fails instead of
silently exporting nothing. Per-item export permission checks also apply to this
existing admin path.
