# Indexing (`OrchardCore.Indexing`)

The `Indexing` module provides a flexible and extensible infrastructure for indexing any kind of data in Orchard Core. It supports multiple index providers—including Lucene, Elasticsearch, and Azure AI Search—and is designed to be fully agnostic of specific data types.

At its core, the module maintains an **append-only log of indexing tasks**, where each task represents either an `Update` or a `Deletion`. This log forms a chronological record of changes that can be queried using a **cursor-based interface**. This design allows consumers to track changes independently and implement custom behavior, such as syncing to external systems, rebuilding search indexes, or reacting to specific data events.

Although often used to index content items, the system is **not limited to content**—you can index any kind of document, such as user records, products, or data from external APIs.

!!! note
    Content item indexing is implemented as a consumer of the core `Indexing` infrastructure. It is optional and does not constrain the indexing module to Orchard Core content items.

## Indexing UI

Starting with Orchard Core version 3, the module provides a unified user interface under **Search → Indexes** in the admin dashboard. This UI supports the creation, configuration, and lifecycle management of indexes. You can:

* Create and configure index profiles
* Reset or rebuild existing indexes. The synchronization that follows runs in the background as a run of the **Index synchronization** [job](../Jobs/README.md), listed with its outcome under **Tools** > **Jobs** > **Runs**. It runs on the server that handled the request when each server keeps its own copy of the index, as with Lucene, and on any server otherwise.
* View provider-specific options
* Configure which data types to index (for example, content types, if applicable)

## Indexing Content Items

While the infrastructure is generic, the module includes built-in support for Orchard Core content items via the `Content` category.

The content indexes are updated at the end of the request that changes content items. Each index gets the current version of these content items from the database, whichever version was changed:

* An index of the published versions keeps the published version when a draft is saved or discarded.
* An index of the latest versions (`IndexLatest`) holds the draft, then the published version again when the draft is discarded.
* Content items without a version that belongs in the index, for example unpublished or deleted ones, are removed from it.

When enabled, content item indexing uses the append-only task log to track changes. Each entry in the log indicates an update or deletion of a content item. Other modules can consume this log using their own cursor positions, enabling them to:

* Process changes at their own pace
* Implement custom search pipelines
* Integrate with analytics, auditing, or event-driven workflows

Each content index stores its own cursor, the id of the last task it processed. Catching up, for example with the **Indexing Worker** feature (`OrchardCore.Indexing.Worker`), processes the tasks that follow the cursor in order:

* The content items that belong in the index are added or updated.
* The documents of the other content items are removed, for example those of the content items that were deleted, unpublished or whose culture changed. An index of the latest versions keeps the content items that were unpublished.
* When documents can't be removed, the cursor stays before their tasks, so the next run processes these tasks again.

An index with a `Culture` other than `any` only holds the content items in this culture. The culture of a content item is the one of its `LocalizationPart`. A content item without a culture is in the default culture of the site, whatever the culture of the request or of the server that updates the index. Without the **Localization** feature (`OrchardCore.Localization`), the default culture is the one of the system, `CultureInfo.InstalledUICulture`.

This event-log-style system encourages loose coupling between the indexing infrastructure and content consumers.

### Keeping the Indexes up to Date on Several Servers

The **Indexing Worker** feature keeps the content indexes up to date with its **Indexes Content Updater** background task, which runs every minute on each server. What it does depends on where the provider of an index keeps it:

| Provider | Where the index is | Who updates it |
|---|---|---|
| Lucene | On the disk of each server, with the position it reached in the task log. | Each server updates its own copy, in the background task. |
| Elasticsearch, Azure AI Search | In a remote service all the servers share. | A single server at a time, as a run of the **Content indexing** [job](../Jobs/README.md). |

The background task takes no lock, so every server runs it, even when a distributed lock is enabled. The background task queues a run of the **Content indexing** job when a shared index has changes to index, and nothing while the indexes are up to date. Two runs are never executed at the same time, whatever the number of servers, and without requiring a distributed lock. A run that succeeds is not kept in the list of runs, as there can be one per minute; a run that fails is listed under **Tools** > **Jobs** > **Runs**.

When a tenant starts on a server, even without the **Indexing Worker** feature, a background job creates the indexes that don't exist, and updates the content indexes that the server keeps for itself with the tasks they didn't process. The updates of the shared indexes are left to the **Content indexing** job, so a shared index that was just created is empty until this job runs. The requests don't wait for this work.

A provider tells that each server keeps its own copy of its indexes when it is registered:

```csharp
services.Configure<IndexingOptions>(options =>
    options.AddIndexingProvider("ProviderName", provider => provider.IsLocal = true));
```

The indexes of a provider that doesn't are considered shared.

## Indexing Other Data (Custom Sources)

The indexing system supports **custom data sources** out of the box. You can index data from:

* External services (e.g., REST APIs)
* Relational or NoSQL databases
* In-memory structures or domain-specific objects

To define a custom source, implement the following interfaces:

* `IIndexManager`: Controls how indexing tasks are managed.
* `IIndexDocumentManager`: Converts entities into indexable documents.
* `IIndexNameProvider`: Provides names for index profiles.

Then, register your custom source in `Startup.cs`:

```csharp
services.AddIndexingSource<CustomSourceIndexManager, CustomSourceDocumentIndexManager, CustomSourceIndexNameProvider>(
    "ProviderName", // e.g., "Lucene", "Elasticsearch", "AzureAISearch"
    "CustomCategory", // Unique source category name
    o =>
    {
        o.DisplayName = S["Custom Source in Provider"];
        o.Description = S["Creates an index for a custom data source using the selected provider."];
    });
```

To index your source from its own indexing tasks, inherit from `NamedIndexingService` and pass it the name of the category. For each task, `GetBuildDocumentIndexAsync` returns the context to build the document of the record. When it returns `null`, or when `ShouldTrackDocumentAsync` returns `false`, the document whose id is the `RecordId` of the task is removed from the index. Use the record id as the document id, so that deleted records are removed.

If you need UI integration, you can:

* Create a custom display driver by inheriting from `DisplayDriver<IndexProfile>` to provide configuration screens
* Implement `IIndexProfileHandler` to react to lifecycle events like index creation, update, or deletion

## Recipe steps

### Create Index Profile step

Index profile can be created during recipe execution using the `IndexProfile` step.

Here is a sample step:

```json
{
  "steps":[
    {
      "name":"CreateOrUpdateIndexProfile",
      "indexes": [
	    {
		    "Id": "The id",
		    "Name": "UniqueName",
            "IndexName": "blogposts",
		    "ProviderName": "ProviderName",
		    "Type": "Content",
		    "Properties": {
			    "ContentIndexMetadata": {
				    "IndexLatest": false,
				    "IndexedContentTypes": ["BlogPosts"],
				    "Culture": "any"
			    }
		    }
	    }
      ]
    }
  ]
}
```

!!! note
    To index Orchard Core content items, use the built-in `Content` category. This ensures full compatibility with the content indexing UI and configuration experience.

### Reset Index Profile Step

Restarts the indexing process from the beginning to update current content items.

Existing entries in the index are preserved; new or updated items are added as needed, and the items that were deleted or unpublished are removed. The re-indexing operation runs asynchronously in the background, ensuring the index is populated without blocking other operations.

```json
{
  "steps":[
    {
      "name":"ResetIndex",
      "indexNames":[
        "IndexName1",
        "IndexName2"
      ]
    }
  ]
}
```

To reset all indices:

```json
{
  "steps":[
    {
      "name":"ResetIndex",
      "IncludeAll":true
    }
  ]
}
```


### rebuild Index Step

Rebuilds the indexing process from the beginning to update current content items.

This operation deletes the existing index and rebuilds it from scratch. The re-indexing process runs asynchronously in the background, ensuring the index is repopulated without blocking other operations.

```json
{
  "steps":[
    {
      "name":"RebuildIndex",
      "indexNames":[
        "IndexName1",
        "IndexName2"
      ]
    }
  ]
}
```

To reset all indices:

```json
{
  "steps":[
    {
      "name":"RebuildIndex",
      "IncludeAll":true
    }
  ]
}
```

## Videos

This video adds site search to your site.

<!-- video:search-overview -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/73AR8SVjZYQ" title="Search: Add Site Search to Your Site" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video creates, rebuilds and resets search indexes.

<!-- video:indexing-indexes -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/GAAOSocJXcE" title="Indexes: Create, Rebuild and Reset Search Indexes" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video indexes your own data and fields in code.

<!-- video:indexing-developer -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/48Q3ElxZqAA" title="Indexing in Code: Index Your Own Data and Fields" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
