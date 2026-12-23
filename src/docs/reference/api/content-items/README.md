# Content item management API (`OrchardCore.Contents`)

The content item management API lists, reads, creates, updates, validates, renders, publishes,
unpublishes, and deletes content items. It also lists, reads, renders, restores, and permanently
deletes individual stored versions. Enable the **Contents** feature
(`OrchardCore.Contents`). The feature advertises the Remote Management capability
`content-items`.

## Authentication and authorization

Every endpoint uses Orchard Core's `Api` authentication scheme, requires both
`AccessRemoteManagement` and `AccessContentApi`, and disables antiforgery validation. See
[Remote Management authentication](../../modules/RemoteManagement/README.md) for API
credential configuration.

`GET /api/content/{contentItemId}`, `POST /api/content`, and `DELETE /api/content/{contentItemId}`
are the exception: they only require `AccessContentApi`, so they stay available without the Remote
Management feature and to callers without a token when the `Anonymous` role holds that permission.

Resource permissions are evaluated in addition to those permissions:

| Operation | Additional permission |
| --- | --- |
| List | `ListContent`, evaluated per content type, plus `ViewContent` for each published item or `PreviewContent` for each unpublished item |
| Get or render a published version | `ViewContent` on the item |
| Get or render a draft/latest unpublished version | `PreviewContent` on the item |
| Create or update a draft; validate; create a draft version | `EditContent` on the item |
| Create/update and publish; publish or unpublish | `EditContent` and/or `PublishContent` as described by the operation |
| Clone | `CloneContent` on the item |
| Discard a draft, delete | `DeleteContent` on the item |
| List versions | `ListContent` on the current item, plus read permission on each version and the current item |
| Show or render an exact version | `ViewContent` if that version is published, otherwise `PreviewContent`, on both that version and the current item |
| Restore a version | Read permission above, plus `EditContent` and `PublishContent` on both versions |
| Delete an archived version | `PreviewContent` and `DeleteContent` on both versions |
| Export an item | `Export`, plus `EditContent` on the item. `AccessContentApi` isn't required |
| Get schema | At least one of `ListContent`, `EditContent`, or `ViewContent` for the type |

Orchard Core's normal ownership and content-type permission rules apply when these permissions
are evaluated. Listing omits content types for which the caller lacks `ListContent` and items
for which the caller lacks resource-aware view or preview permission rather than returning
`403`.

Unauthenticated requests return `401 Unauthorized`. Any required permission failure returns
`403 Forbidden` Problem Details:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Forbidden",
  "status": 403,
  "detail": "You do not have sufficient permissions to complete this request"
}
```

## Base route

`/api/content`

All request and response bodies use `application/json`.

### Common headers

| Header | Required | Value |
| --- | --- | --- |
| `Authorization` | Yes | Credentials for the configured `Api` scheme, for example `Bearer <token>`. |
| `Content-Type` | For requests with a body | `application/json` |
| `Accept` | No | `application/json` |
| `If-Match` | No | The `ETag` of the version to update, for the `PUT` operations. See [Concurrent updates](#concurrent-updates). |

## Endpoints

| Method | Path | Purpose |
| --- | --- | --- |
| `GET` | `/api/content` | List content items |
| `GET` | `/api/content/{contentItemId}` | Get one version |
| `POST` | `/api/content` | Create or update and optionally publish |
| `POST` | `/api/content:create-draft` | Create a new draft |
| `PUT` | `/api/content/{contentItemId}` | Update and publish |
| `PUT` | `/api/content/{contentItemId}/draft` | Update and keep as draft |
| `POST` | `/api/content/{contentItemId}:draft` | Create or refresh a draft version |
| `POST` | `/api/content/{contentItemId}:publish` | Publish the draft |
| `POST` | `/api/content/{contentItemId}:unpublish` | Unpublish the published version |
| `POST` | `/api/content/{contentItemId}:clone` | Clone into a new draft item |
| `POST` | `/api/content/{contentItemId}:discard-draft` | Discard the draft version |
| `DELETE` | `/api/content/{contentItemId}` | Delete the latest version |
| `POST` | `/api/content:bulk` | Publish, unpublish, or delete several items |
| `POST` | `/api/content:validate` | Validate a create/existing draft payload |
| `POST` | `/api/content/{contentItemId}:validate` | Validate an update |
| `GET` | `/api/content/{contentItemId}/render` | Render a version |
| `GET` | `/api/content/schema/{contentType}` | Get the type's JSON Schema |
| `GET` | `/api/content/{contentItemId}/versions` | List readable versions, newest first |
| `GET` | `/api/content/versions/{contentItemVersionId}` | Get an exact stored version |
| `GET` | `/api/content/versions/{contentItemVersionId}/render` | Render an exact stored version |
| `POST` | `/api/content/versions/{contentItemVersionId}:restore` | Restore into a new unpublished draft |
| `DELETE` | `/api/content/versions/{contentItemVersionId}` | Permanently delete an archived version |
| `GET` | `/api/content/{contentItemId}/export` | Export an item as JSON |

## Shared contracts

### Content item JSON

Content item documents use the following exact, Pascal-cased well-known property names:

| Property | Type | Notes |
| --- | --- | --- |
| `ContentItemId` | string or null | Logical identifier shared by all versions. Omit for a new item. |
| `ContentItemVersionId` | string or null | Version identifier; generated by the content manager. |
| `ContentType` | string or null | Required when creating; must name an existing content type. It cannot be changed by an update. |
| `DisplayText` | string or null | Display text. |
| `Latest` | boolean | Version-state value. |
| `Published` | boolean | Version-state value. |
| `ModifiedUtc` | string(date-time) or null | Version update time. |
| `PublishedUtc` | string(date-time) or null | Publication time. |
| `CreatedUtc` | string(date-time) or null | Creation/first-publication time. |
| `Owner` | string or null | Creator user ID. |
| `Author` | string or null | Last modifier's user name. |
| `<part name>` | object | Content-type-specific part data. |

`Author` is always controlled by the server: any incoming value is discarded and replaced with
the current server value. An omitted or empty `Owner` preserves the current owner, so ownership
cannot be cleared; a new item uses the authenticated creator. Changing to a different nonempty
owner requires `EditContentOwner` for the content item, and owner equality is ordinal and
case-sensitive.

The remaining top-level members and all nested part/field members depend on the content
definition and enabled modules. Use the schema endpoint for the current contract. The schema
marks IDs, state flags, and timestamps as read-only and requires `ContentType`; it permits
additional properties.

Representative `Article` document:

```json
{
  "ContentItemId": "4xyz6d8qk2s9r1n7m5p3t0vabc",
  "ContentItemVersionId": "4xyz6d8qk2s9r1n7m5p3t0vabd",
  "ContentType": "Article",
  "DisplayText": "API reference",
  "Latest": true,
  "Published": true,
  "ModifiedUtc": "2026-08-29T01:25:00Z",
  "PublishedUtc": "2026-08-29T01:25:00Z",
  "CreatedUtc": "2026-08-29T01:20:00Z",
  "Owner": "4abc",
  "Author": "admin",
  "TitlePart": {
    "Title": "API reference"
  }
}
```

### Partial content updates

For existing items, save, update and update-draft merge the supplied part and field properties.
Omitted properties keep their current values. An explicit JSON `null` clears a nullable value;
for example, `{"PublishLaterPart":{"ScheduledPublishUtc":null}}` clears a publication schedule.
Arrays replace the existing array in full, so preserve any embedded items that should remain.
Validation uses the same merge rules without persisting the candidate. A null value must still
satisfy the live schema and content validation rules. Server-managed identity/state properties
and the ownership restrictions above remain in effect.

### Concurrent updates

Reading, saving and updating a content item returns its version in the `ETag` header. The two
`PUT` operations accept it in the optional `If-Match` header, and answer `412 Precondition Failed`
without changing anything when the latest version of the item has other content. See
[Optimistic concurrency](../README.md#optimistic-concurrency).

An update replaces the latest version, so read the item with `version=latest` first: the published
version has another tag than a draft with other content. The tag covers the content, the display text and the owner,
and not the version IDs, dates and publication state. Publishing an item, or creating
a draft without changing it, keeps its tag.

### Version selection

Endpoints with a `version` query parameter accept:

| Value | Selection |
| --- | --- |
| `published` | Published version; this is the default. |
| `draft` | A required draft version. |
| `latest` | Latest version, published or draft. |

Matching is case-insensitive. Any other value follows the default and selects the published
version; it is not a validation error.

### Problem and validation responses

A missing item, content type, required draft, or unusable create/update target returns
`404 Not Found`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Not Found",
  "status": 404
}
```

A save-time content handler validation failure returns `400 Bad Request` validation Problem
Details. Keys and messages are contributed by the content type's validators and are therefore
schema dependent:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "detail": "The Title field is required.",
  "errors": {
    "TitlePart.Title": [
      "The Title field is required."
    ]
  }
}
```

Malformed JSON or a missing required JSON body also returns `400`. The explicit missing-body
response for save operations has title `Bad request` and detail
`A content item payload is required.`. Version restoration and deletion return `409 Conflict` for protected states described below.

### Payload type validation

Create, save, update, and validation endpoints check the submitted JSON against
registered content part and field types before running content handlers or
creating/updating a draft. This includes dynamically attached fields and embedded
content items in Bags and Flows. Third-party modules participate through their
registered CLR types and serializer contracts; no CLI rebuild is needed.

For example, `TitlePart.Title` accepts a string, not an object. Invalid property
types or formats return `400 Bad Request` Validation Problem Details:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "TitlePart.Title": [
      "The value has an invalid JSON type or format for this property."
    ]
  }
}
```

Array elements include their index in the error path, for example
`BagPart.ContentItems[0].TitlePart.Title`. Unknown extension properties remain
allowed; this check is not a complete JSON Schema validator. Nulls, numeric
strings, enums, and custom converters follow Orchard's registered serialization
contracts. Required fields and other content rules are still checked by handlers.
A rejected payload does not persist a draft or change the published version.
Restoring a stored version also checks its part/field data before restoration.

For a new item, `ContentType` is required and must name an existing type; missing
or unknown types return a `ContentType` validation error, not `404`. For an update,
identify the existing item with `validate-update <content-item-id>` or provide
`ContentItemId` in the `validate` body. A nonexistent item still returns `404`.

```bash
pomi content items validate --body '{"ContentType":"BlogPost","TitlePart":{"Title":"Hello"}}'
pomi content items validate-update <content-item-id> --body '{"TitlePart":{"Title":"Revised title"}}'
```

These commands validate without saving. Invalid data returns a nonzero CLI exit
code and the field errors; `--output json` preserves the structured error response.

## Operations

### List content items

`GET /api/content`

| Query parameter | Type | Default | Behavior |
| --- | --- | --- | --- |
| `contentType` | string | none | Limits the query to one type. An unknown type produces an empty page. |
| `status` | string | `published` | `published`, `draft`, or `latest`; any other value selects published. |
| `skip` | integer | `0` | Values below `0` are normalized to `0`. |
| `take` | integer | `20` | Clamped to the inclusive range `1` through `100`. |
| `q` | string | none | A filter in the syntax of the admin content list. Text matches the display text, and named terms such as `stereotype:Widget` also apply. The `status`, `sort`, and, when set, `contentType` parameters replace the same terms in the filter. Without `contentType`, a filter only returns content types that are listable. |
| `sort` | string | `modifiedUtc` | `modifiedUtc` or `publishedUtc`, newest first, or `displayText`, ascending. Case-insensitive. Any other value returns `400`. |

```bash
curl -H "Authorization: Bearer $TOKEN" \
  "https://localhost:5001/api/content?contentType=Article&status=published&q=reference&sort=displayText&skip=0&take=20"
```

The service first checks `ListContent` once per content type against a synthetic item. Types or
items the caller cannot access are omitted rather than producing `403`. Results follow `sort`, and
then index ID ascending.

A caller who can view the items of others in all the listed types, with `ViewContent` for published
items and `PreviewContent` for the others, is paged in the database and gets an exact `totalCount`.

Otherwise, for example with only `ViewOwnContent`, each item is checked before `skip` and `take` apply.
The scan stops as soon as an item is known to exist after the requested page, and after 5,000 versions
at most. The response then has `"totalCountIsEstimate": true`, and `totalCount` is the number of items
the caller can view among those read, so more can exist. Keep requesting pages until one comes back
with fewer than `take` items. Items past the scan limit aren't reachable: use `contentType` to narrow
the list. The property is omitted when `totalCount` is exact.

`200 OK` returns:

```json
{
  "skip": 0,
  "take": 20,
  "totalCount": 1,
  "items": [
    {
      "ContentItemId": "4xyz6d8qk2s9r1n7m5p3t0vabc",
      "ContentItemVersionId": "4xyz6d8qk2s9r1n7m5p3t0vabd",
      "ContentType": "Article",
      "DisplayText": "API reference",
      "Latest": true,
      "Published": true,
      "ModifiedUtc": "2026-08-29T01:25:00Z",
      "PublishedUtc": "2026-08-29T01:25:00Z",
      "CreatedUtc": "2026-08-29T01:20:00Z",
      "Owner": "4abc",
      "Author": "admin",
      "TitlePart": {
        "Title": "API reference"
      }
    }
  ]
}
```

Also returns `400` for an unsupported `sort`, `401`, or `403`.

### Get a content item

`GET /api/content/{contentItemId}`

| Parameter | Location | Type | Required | Default |
| --- | --- | --- | --- | --- |
| `contentItemId` | path | string | Yes | — |
| `version` | query | string | No | `published` |

```bash
curl -H "Authorization: Bearer $TOKEN" \
  "https://localhost:5001/api/content/4xyz6d8qk2s9r1n7m5p3t0vabc?version=latest"
```

`200 OK` returns the selected, schema-dependent content item:

```json
{
  "ContentItemId": "4xyz6d8qk2s9r1n7m5p3t0vabc",
  "ContentItemVersionId": "4xyz6d8qk2s9r1n7m5p3t0vabd",
  "ContentType": "Article",
  "DisplayText": "API reference",
  "Latest": true,
  "Published": true,
  "ModifiedUtc": "2026-08-29T01:25:00Z",
  "PublishedUtc": "2026-08-29T01:25:00Z",
  "CreatedUtc": "2026-08-29T01:20:00Z",
  "Owner": "4abc",
  "Author": "admin",
  "TitlePart": {
    "Title": "API reference"
  }
}
```

Requires `ViewContent` when the selected item is published, otherwise `PreviewContent`. Also
returns `401`, `403`, or `404`.

### Create or update a content item

`POST /api/content`

| Parameter | Location | Type | Required | Default |
| --- | --- | --- | --- | --- |
| `draft` | query | boolean | No | `false` |
| body | body | content item | Yes | — |

With no body `ContentItemId`, this creates an item and retries can create additional items. A
supplied ID is preserved: an unknown ID creates that exact logical item, while an existing ID
updates its current state. A repeated save is a no-op only when the requested publication state
already matches and the supplied content is equivalent. Equivalence compares supplied
`ContentType`, `DisplayText`, and `Owner` exactly, ignores server-managed well-known properties,
and requires deep JSON equality for every supplied custom top-level part or property. Omitted
properties are not compared. `draft=false` publishes after saving and requires `EditContent` plus
`PublishContent`; `draft=true` keeps a draft and requires `EditContent`.

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "ContentType": "Article",
    "DisplayText": "API reference",
    "TitlePart": {
      "Title": "API reference"
    }
  }' \
  "https://localhost:5001/api/content?draft=false"
```

`200 OK` returns the complete created or updated document:

```json
{
  "ContentItemId": "4xyz6d8qk2s9r1n7m5p3t0vabc",
  "ContentItemVersionId": "4xyz6d8qk2s9r1n7m5p3t0vabd",
  "ContentType": "Article",
  "DisplayText": "API reference",
  "Latest": true,
  "Published": true,
  "ModifiedUtc": "2026-08-29T01:25:00Z",
  "PublishedUtc": "2026-08-29T01:25:00Z",
  "CreatedUtc": "2026-08-29T01:20:00Z",
  "Owner": "4abc",
  "Author": "admin",
  "TitlePart": {
    "Title": "API reference"
  }
}
```

Also returns `400`, `401`, `403`, or `404`.

### Create a draft content item

`POST /api/content:create-draft`

The required body is a content item whose `ContentType` exists. Omit `ContentItemId` to create a
draft with a generated ID; that form is not retry-safe. Supplying an ID creates that exact logical
item. If the ID already exists and the supplied content is equivalent by the comparison rules
above, the endpoint returns the existing item with `201 Created` even when that item is currently
published. Different content returns `400` validation Problem Details with key `ContentItemId`
and message `A content item with this id already exists with different content.`. Requires
`EditContent`; this operation does not return `409`.

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "ContentItemId": "4xyz6d8qk2s9r1n7m5p3t0vabc",
    "ContentType": "Article",
    "DisplayText": "Draft article",
    "TitlePart": {
      "Title": "Draft article"
    }
  }' \
  https://localhost:5001/api/content:create-draft
```

`201 Created` returns the draft and sets `Location` to `/api/content/{ContentItemId}`:

```json
{
  "ContentItemId": "4xyz6d8qk2s9r1n7m5p3t0vabc",
  "ContentItemVersionId": "4xyz6d8qk2s9r1n7m5p3t0vabd",
  "ContentType": "Article",
  "DisplayText": "Draft article",
  "Latest": true,
  "Published": false,
  "ModifiedUtc": "2026-08-29T01:25:00Z",
  "PublishedUtc": null,
  "CreatedUtc": "2026-08-29T01:20:00Z",
  "Owner": "4abc",
  "Author": "admin",
  "TitlePart": {
    "Title": "Draft article"
  }
}
```

Also returns `400`, `401`, or `403`.

### Update and publish a content item

`PUT /api/content/{contentItemId}`

`contentItemId` is a required string path parameter. The required content item body is merged
into the required draft; arrays are replaced rather than concatenated. The route ID identifies
the item. A nonblank `ContentType` must match its existing type. An equivalent retry is a no-op
when the item is already published; supplied fields use the comparison rules described above.
Requires `EditContent` and `PublishContent`.

```bash
curl -X PUT -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "ContentType": "Article",
    "DisplayText": "Updated article",
    "TitlePart": {
      "Title": "Updated article"
    }
  }' \
  https://localhost:5001/api/content/4xyz6d8qk2s9r1n7m5p3t0vabc
```

`200 OK` returns the published content item:

```json
{
  "ContentItemId": "4xyz6d8qk2s9r1n7m5p3t0vabc",
  "ContentItemVersionId": "4xyz6d8qk2s9r1n7m5p3t0vabd",
  "ContentType": "Article",
  "DisplayText": "Updated article",
  "Latest": true,
  "Published": true,
  "ModifiedUtc": "2026-08-29T01:30:00Z",
  "PublishedUtc": "2026-08-29T01:30:00Z",
  "CreatedUtc": "2026-08-29T01:20:00Z",
  "Owner": "4abc",
  "Author": "admin",
  "TitlePart": {
    "Title": "Updated article"
  }
}
```

Changing `ContentType` produces a `400` validation error with key `ContentType` and message
`The content type cannot be changed.`. Also returns `401`, `403`, `404`, or `412` with a stale `If-Match`.

### Update a draft content item

`PUT /api/content/{contentItemId}/draft`

The path ID and content item body are required. The body is merged into the required draft,
arrays are replaced, and the item remains unpublished. An equivalent retry is a no-op when the
item is already unpublished; supplied fields use the comparison rules described above. Requires
`EditContent`.

```bash
curl -X PUT -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "ContentType": "Article",
    "DisplayText": "Revised draft",
    "TitlePart": {
      "Title": "Revised draft"
    }
  }' \
  https://localhost:5001/api/content/4xyz6d8qk2s9r1n7m5p3t0vabc/draft
```

`200 OK` returns the saved draft:

```json
{
  "ContentItemId": "4xyz6d8qk2s9r1n7m5p3t0vabc",
  "ContentItemVersionId": "4xyz6d8qk2s9r1n7m5p3t0vabe",
  "ContentType": "Article",
  "DisplayText": "Revised draft",
  "Latest": true,
  "Published": false,
  "ModifiedUtc": "2026-08-29T01:32:00Z",
  "PublishedUtc": null,
  "CreatedUtc": "2026-08-29T01:20:00Z",
  "Owner": "4abc",
  "Author": "admin",
  "TitlePart": {
    "Title": "Revised draft"
  }
}
```

Also returns `400`, `401`, `403`, `404`, or `412` with a stale `If-Match`.

### Create or refresh a draft version

`POST /api/content/{contentItemId}:draft`

`contentItemId` is a required string path parameter. No body or query parameters are accepted.
The latest version is passed to the content manager's draft-saving operation, then the required
draft is returned. If an editable draft already exists, repeating the request returns that draft
without creating another version. Requires `EditContent`.

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" \
  https://localhost:5001/api/content/4xyz6d8qk2s9r1n7m5p3t0vabc:draft
```

`200 OK` returns the schema-dependent draft:

```json
{
  "ContentItemId": "4xyz6d8qk2s9r1n7m5p3t0vabc",
  "ContentItemVersionId": "4xyz6d8qk2s9r1n7m5p3t0vabe",
  "ContentType": "Article",
  "DisplayText": "API reference",
  "Latest": true,
  "Published": false,
  "ModifiedUtc": "2026-08-29T01:32:00Z",
  "PublishedUtc": null,
  "CreatedUtc": "2026-08-29T01:20:00Z",
  "Owner": "4abc",
  "Author": "admin",
  "TitlePart": {
    "Title": "API reference"
  }
}
```

Also returns `401`, `403`, or `404`.

### Publish a content item

`POST /api/content/{contentItemId}:publish`

`contentItemId` is required. No body or query parameters. A draft version is published; if the
item is already published, the current published item is returned without another transition.
Requires `PublishContent`.

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" \
  https://localhost:5001/api/content/4xyz6d8qk2s9r1n7m5p3t0vabc:publish
```

`200 OK` returns the published document:

```json
{
  "ContentItemId": "4xyz6d8qk2s9r1n7m5p3t0vabc",
  "ContentItemVersionId": "4xyz6d8qk2s9r1n7m5p3t0vabe",
  "ContentType": "Article",
  "DisplayText": "API reference",
  "Latest": true,
  "Published": true,
  "ModifiedUtc": "2026-08-29T01:32:00Z",
  "PublishedUtc": "2026-08-29T01:33:00Z",
  "CreatedUtc": "2026-08-29T01:20:00Z",
  "Owner": "4abc",
  "Author": "admin",
  "TitlePart": {
    "Title": "API reference"
  }
}
```

Also returns `401`, `403`, or `404`.

### Unpublish a content item

`POST /api/content/{contentItemId}:unpublish`

`contentItemId` is required. No body or query parameters. A published version is unpublished; if
the item is already unpublished, its latest version is returned without another transition.
Requires `PublishContent`.

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" \
  https://localhost:5001/api/content/4xyz6d8qk2s9r1n7m5p3t0vabc:unpublish
```

`200 OK` returns the latest version after unpublishing:

```json
{
  "ContentItemId": "4xyz6d8qk2s9r1n7m5p3t0vabc",
  "ContentItemVersionId": "4xyz6d8qk2s9r1n7m5p3t0vabe",
  "ContentType": "Article",
  "DisplayText": "API reference",
  "Latest": true,
  "Published": false,
  "ModifiedUtc": "2026-08-29T01:32:00Z",
  "PublishedUtc": null,
  "CreatedUtc": "2026-08-29T01:20:00Z",
  "Owner": "4abc",
  "Author": "admin",
  "TitlePart": {
    "Title": "API reference"
  }
}
```

Also returns `401`, `403`, or `404`.

### Clone a content item

`POST /api/content/{contentItemId}:clone`

No body or query parameters. Creates a new content item as a draft from the latest version, and
requires `CloneContent`. `201 Created` returns the clone, with its URL in the `Location` header.

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" \
  https://localhost:5001/api/content/4xyz6d8qk2s9r1n7m5p3t0vabc:clone
```

Also returns `401`, `403`, `404` for an unknown item, or `409` when a content handler refuses the clone.

### Discard a draft

`POST /api/content/{contentItemId}:discard-draft`

No body or query parameters. Removes the draft version and requires `DeleteContent`. The published
version becomes the latest one. A content item that was never published is removed.
`204 No Content` confirms it.

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" \
  https://localhost:5001/api/content/4xyz6d8qk2s9r1n7m5p3t0vabc:discard-draft
```

Also returns `401`, `403`, or `404` for an unknown item or one whose latest version is published.

### Delete a content item

`DELETE /api/content/{contentItemId}`

`contentItemId` is required. No body or query parameters. Deletes the latest version through
the content manager and requires `DeleteContent`. This route keeps its original contract, which
returns the deleted item rather than `204 No Content`.

```bash
curl -X DELETE -H "Authorization: Bearer $TOKEN" \
  https://localhost:5001/api/content/4xyz6d8qk2s9r1n7m5p3t0vabc
```

`200 OK` returns the deleted latest content item:

```json
{
  "ContentItemId": "4xyz6d8qk2s9r1n7m5p3t0vabc",
  "ContentItemVersionId": "4xyz6d8qk2s9r1n7m5p3t0vabe",
  "ContentType": "Article",
  "DisplayText": "API reference",
  "Latest": true,
  "Published": false,
  "ModifiedUtc": "2026-08-29T01:32:00Z",
  "PublishedUtc": null,
  "CreatedUtc": "2026-08-29T01:20:00Z",
  "Owner": "4abc",
  "Author": "admin",
  "TitlePart": {
    "Title": "API reference"
  }
}
```

Also returns `401`, `403`, or `404` for an unknown item.

### Bulk publish, unpublish, or delete

`POST /api/content:bulk`

```json
{
  "action": "publish",
  "contentItemIds": ["4xyz6d8qk2s9r1n7m5p3t0vabc", "4unknown"]
}
```

| Body property | Type | Constraints |
| --- | --- | --- |
| `action` | string | `publish`, `unpublish`, or `delete`. |
| `contentItemIds` | array of string | From 1 through 100 nonempty identifiers. Duplicates are applied once. |

Each item goes through the same lookup and permission check as its single-item route. An item the
caller can't change, or that doesn't exist, doesn't stop the others. `200 OK` returns a `status` per
item, which is what the single-item route would return: `200`, `403`, or `404`.

```json
{
  "action": "publish",
  "results": [
    { "contentItemId": "4xyz6d8qk2s9r1n7m5p3t0vabc", "status": 200 },
    { "contentItemId": "4unknown", "status": 404 }
  ]
}
```

Also returns `400` Validation Problem Details for an invalid request, `401`, or `403` without
`AccessContentApi` or `AccessRemoteManagement`. The changes are saved together when the request ends.

### Validate a content item payload

`POST /api/content:validate`

The content item body is required. If it includes `ContentItemId`, the API validates an update
to a detached copy of the latest item; otherwise `ContentType` must identify an existing type
and the API validates a new item. Requires `EditContent`. Validation invokes content handlers
but does not create a draft or persist the merged item.

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "ContentType": "Article",
    "TitlePart": {
      "Title": ""
    }
  }' \
  https://localhost:5001/api/content:validate
```

`200 OK` returns `{"isValid":true,"errors":{}}` for valid content. Invalid
content returns `400 Bad Request` Validation Problem Details, including a field
path and its validation messages under `errors`. Both structural type failures
and content-handler validation failures use this error status.

Error keys/messages are content-type dependent. Also returns `401`, `403`, or `404`.

### Validate a content item update

`POST /api/content/{contentItemId}:validate`

`contentItemId` and the content item body are required. The API merges the body into a
detached copy of the latest item, validates it without saving or creating a draft, and
requires `EditContent`. A supplied body `ContentItemId` must match the route ID.
Invalid payloads return `400` Validation Problem Details.

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "ContentType": "Article",
    "TitlePart": {
      "Title": "Valid title"
    }
  }' \
  https://localhost:5001/api/content/4xyz6d8qk2s9r1n7m5p3t0vabc:validate
```

`200 OK` returns:

```json
{
  "isValid": true,
  "errors": {}
}
```

Also returns `401`, `403`, or `404`.

### Render a content item

`GET /api/content/{contentItemId}/render`

| Parameter | Location | Type | Required | Default |
| --- | --- | --- | --- | --- |
| `contentItemId` | path | string | Yes | — |
| `version` | query | string | No | `published` |
| `displayType` | query | string | No | `Detail` |

`displayType` is passed to display management; available display types and resulting markup
depend on the content type, placement, theme, and enabled features. Requires `ViewContent` for
a published item or `PreviewContent` otherwise.

```bash
curl -H "Authorization: Bearer $TOKEN" \
  "https://localhost:5001/api/content/4xyz6d8qk2s9r1n7m5p3t0vabc/render?version=published&displayType=Detail"
```

`200 OK` returns:

```json
{
  "contentItemId": "4xyz6d8qk2s9r1n7m5p3t0vabc",
  "contentItemVersionId": "4xyz6d8qk2s9r1n7m5p3t0vabd",
  "displayType": "Detail",
  "html": "<article><h1>API reference</h1></article>"
}
```

The `html` value is dynamic. Also returns `401`, `403`, or `404`.

### Get a content item JSON Schema

`GET /api/content/schema/{contentType}`

`contentType` is a required string path parameter. No body or query parameters. The caller
must have at least one of `ListContent`, `EditContent`, or `ViewContent` for that type.

```bash
curl -H "Authorization: Bearer $TOKEN" \
  https://localhost:5001/api/content/schema/Article
```

`200 OK` returns a JSON Schema Draft 2020-12 document generated from the current content
definition and registered CLR part/field types. Property descriptions are
derived from runtime annotations on those CLR models, so contributed parts and
fields can describe their own JSON contract:

```json
{
  "contentType": "Article",
  "schema": {
    "$schema": "https://json-schema.org/draft/2020-12/schema",
    "title": "Article",
    "type": "object",
    "properties": {
      "ContentItemId": {
        "type": ["string", "null"],
        "readOnly": true
      },
      "ContentType": {
        "type": ["string", "null"],
        "const": "Article"
      },
      "DisplayText": {
        "type": ["string", "null"]
      },
      "TitlePart": {
        "type": "object",
        "properties": {
          "Title": {
            "type": ["string", "null"]
          }
        }
      }
    },
    "required": ["ContentType"],
    "additionalProperties": true
  }
}
```

The complete `properties`, descriptions, defaults, and references are schema dependent.
Also returns `401`, `403`, or `404`.

## Manage specific versions

A `ContentItemId` identifies the logical item across its history. A
`ContentItemVersionId` identifies one stored version. Use the latter for all
`content versions` commands except `list`. These commands are discovered from
the tenant's OpenAPI document; run `pomi api refresh --force` after updating the server.

```bash
pomi content versions list <content-item-id> --take 20
pomi content versions show <version-id> --output json > version.json
pomi content versions render <version-id> --display-type Detail
pomi content versions restore <version-id>
```

Restoration creates a new draft with a new version ID. Inspect it before publishing
with `pomi content items publish <content-item-id>`. It does not change the existing
published version. If a draft already exists, inspect that draft first; explicitly
use `--replace-draft true` to archive it and create the restored draft.

```bash
pomi content items show <content-item-id> --version draft
pomi content versions restore <version-id> --replace-draft true
pomi content versions delete <archived-version-id> --force
```

Deletion is permanent and only accepts archived versions (`Latest=false` and
`Published=false`). It does not delete the logical item, media, related content,
or audit events. Use `pomi content items delete` for the item's normal removal
lifecycle. Published versions and current drafts cannot be purged by version ID.

### Version list

`GET /api/content/{contentItemId}/versions` takes a required logical item ID and
optional integer `skip` (default `0`, minimum `0`) and `take` (default `20`, clamped
to `1`–`100`). It returns `200` with the same `{skip, take, totalCount, items}`
envelope as the content list. Each item is a complete content document including
`ContentItemVersionId`, `Latest`, `Published`, `ModifiedUtc`, and `Author`.

Results include published, draft, and archived versions ordered by document
creation order, newest first. Read permissions are checked before paging and
counting; unauthorized versions are omitted. `ListContent` is required on the
current item, otherwise the request returns `403`. An unknown item returns `404`.
Like other offset lists, concurrent edits or pruning can change pages between requests.

### Version read and render

`GET /api/content/versions/{contentItemVersionId}` returns `200` and the exact
content document. It never creates a draft. A version ID does not mean an immutable
snapshot: an editable draft can be updated while retaining its version ID.

`GET /api/content/versions/{contentItemVersionId}/render` accepts optional string
`displayType` (default `Detail`). It returns `200` with `contentItemId`,
`contentItemVersionId`, `displayType`, and `html`, using the render response shown
above. Rendering uses the tenant's **current** theme, templates, and related
content; it does not reconstruct historical site appearance.

Both operations return `404` if the version no longer exists. Published versions
require `ViewContent`; drafts and archived versions require `PreviewContent`.
The same permission is checked on both the requested version and the current
item, so historical ownership does not grant access after ownership changes.
For removed items with retained history, the newest stored version is used as
the current resource for authorization.

### Version restore

`POST /api/content/versions/{contentItemVersionId}:restore` takes no body and
accepts optional boolean `replaceDraft` (default `false`). In addition to read
permission, it requires `EditContent` and `PublishContent` on the source and
current item. It clones the source, preserves the current owner, and runs
Orchard's restoration handlers and content validation.

`201 Created` returns the full restored content document with the same
`ContentItemId`, a new `ContentItemVersionId`, `Latest=true`, and `Published=false`.
The source document is preserved. The current published version remains published.
An existing draft is preserved unless `replaceDraft=true`, which archives it.

An existing draft without that option returns `409` Problem Details. Validation
failures return `400` Validation Problem Details with messages under the empty
`errors` key. A missing source returns `404`. Each successful request creates a
new version: after a timeout, inspect the latest draft before retrying, especially
when using `replaceDraft=true`. This endpoint does not publish automatically. It has no `If-Match`
precondition; coordinate concurrent editorial changes before restoring or purging
versions. The draft check is not a lock against another editor.

### Version delete

`DELETE /api/content/versions/{contentItemVersionId}` takes no body or query
parameters. It requires read permission and `DeleteContent` on the version and
current item. It uses the same document deletion approach as archived-version
pruning, without running the logical item's removal lifecycle.

`204 No Content` confirms the deletion. An unknown version returns `404`. A latest or
published version returns `409` Problem Details and remains unchanged. For example:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "Only archived versions can be permanently deleted. This version is latest or published; use the content item lifecycle commands first."
}
```

All five version operations also return `401` for missing authentication and
`403` for missing required permissions, using the shared Problem Details contract.

## Export a content item

`GET /api/content/{contentItemId}/export`

Returns the JSON document that the admin downloads for the item. The endpoint is provided by the
`OrchardCore.Contents.Deployment.Download` feature, and requires `AccessRemoteManagement`, `Export`
and `EditContent` on the item.

| Query parameter | Type | Default | Description |
| --- | --- | --- | --- |
| `latest` | Boolean | `false` | Exports the latest version, including a draft, instead of the published one. |

```bash
curl -H "Authorization: Bearer $TOKEN" \
  "https://localhost:5001/api/content/4xyz6d8qk2s9r1n7m5p3t0vabc/export?latest=true"
```

`200 OK` returns the content item, in the format of [Content item JSON](#content-item-json). Also
returns `401`, `403`, or `404` when the item doesn't have the requested version. To move content between sites, see
[Remote content export](../../modules/Contents/README.md#remote-content-export).

## Endpoint coverage and sources

This page covers all 23 routes mapped by:

* `src/OrchardCore.Modules/OrchardCore.Contents/Endpoints/Api/ContentManagementApiEndpoints.cs`
* `src/OrchardCore.Modules/OrchardCore.Contents/Endpoints/Api/ContentVersionApiEndpoints.cs`
* `src/OrchardCore.Modules/OrchardCore.Contents/Deployment/Download/ContentExportEndpoints.cs`

Contracts and behavior were also derived from:

* `src/OrchardCore.Modules/OrchardCore.Contents/Models/Api/ContentApiModels.cs`
* `src/OrchardCore.Modules/OrchardCore.Contents/Services/ContentApiService.cs`
* `src/OrchardCore.Modules/OrchardCore.Contents/Services/ContentPayloadValidator.cs`
* `src/OrchardCore/OrchardCore.ContentManagement.Abstractions/ContentItem.cs`
* `src/OrchardCore/OrchardCore.ContentManagement.Abstractions/ContentItemConverter.cs`
* `test/OrchardCore.Tests/Modules/OrchardCore.Contents/ContentItemSchemaBuilderTests.cs`
* `test/OrchardCore.Tests/Apis/RemoteManagement/ContentAndWorkflowEndpointMetadataTests.cs`

### Read and validation side effects

`show --version draft` reads an existing draft; it returns `404` when an item
has only a published version. Use the explicit `draft` command to create a
draft version. Reading or rendering a draft never creates one.

`validate-update` validates a detached copy and does not run content update
workflows or persist a draft. Route/body identifier mismatches are rejected.
Content validation errors are returned as HTTP 400 Validation Problem Details,
including when the request is handled through minimal API endpoints.
An unchanged save of a published item is idempotent and creates no extra version.
