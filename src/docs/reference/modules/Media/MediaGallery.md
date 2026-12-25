# Media gallery

The Media Gallery is a Vue 3 application that provides the admin UI for managing media files and folders.

## Authentication

The gallery talks to the Media API — the `api/media` endpoints, the TUS upload endpoint, and the media SignalR hub. The API authenticates through one of two schemes, selected by the **Authentication scheme** setting (**Settings → Media → API**, `MediaApiSettings.AuthenticationScheme`). Exactly one is active at a time:

### Cookie (default)

The gallery works out of the box: requests use the ambient same-origin admin cookie, and mutating requests (uploads, renames, moves, deletes) carry the antiforgery token, which the API validates. No additional setup is needed.

### Bearer (OAuth2 + PKCE) {#bearer-oauth2-pkce}

The API accepts only Bearer tokens via the `"Api"` scheme, and the gallery acquires one **silently**: an OAuth2 authorization-code + PKCE flow runs in a hidden iframe (`prompt=none`) against the tenant's OpenID Connect server, using the existing admin cookie session — no interactive login. The token auto-renews and is attached to every API call, Uppy/TUS upload request, and the SignalR connection. A request rejected with `401` is retried once after a silent renewal.

If you use this mode, you **must** enable the **OpenID Token Validation** feature (`OrchardCore.OpenId.Validation`) so Orchard Core can validate the `access_token` sent by the SPA and the SignalR client.

To provision this mode, run the **Media API — Bearer/PKCE** recipe (Tools → Recipes). It switches the authentication scheme to `Bearer`, enables the OpenID Server, Token Validation, and Management features, turns on the authorization-code flow with PKCE required, and registers a public (secret-less) `media_gallery` OpenID application whose redirect URI points at the gallery's silent-renew page. Before running it:

1. Replace `https://localhost:5001` in the `RedirectUris` and `PostLogoutRedirectUris` of the `media_gallery` application with your tenant's real origin. Keep the path `/OrchardCore.Media/media-gallery-oidc-silent.html`: the redirect URI must match exactly, including any tenant URL prefix.
2. If the recipe doesn't run on the `Default` tenant, replace `Default` in the `OpenIdValidationSettings` step with the name of your tenant. The token validation needs exactly one of `Tenant` or `Authority`: with neither, the `"Api"` scheme isn't registered and every bearer call returns `401`.
3. Make sure gallery users have roles granting the media permissions — the `roles` scope carries them into the token, and the Media API checks them.

### Standalone external app

The gallery SPA can also run on its own origin, outside the Orchard admin. Since there is no ambient Orchard cookie on the app origin, the first token acquisition uses an interactive redirect login instead of the hidden iframe; renewal is still silent. Two additional recipes configure this:

- **Media API — Standalone external app** — layers the cross-origin (CORS) configuration and the standalone redirect URIs on top of the Bearer/PKCE recipe. Apply **Media API — Bearer/PKCE** first. Before running it, replace `https://media.example.com` with the origin of the standalone app (scheme, host and port) and `https://localhost:5001` with your tenant's origin. CORS origins are origins only: no path and no trailing slash. The redirect URIs must match exactly the `callback.html` and `silent-callback.html` pages the app serves.
- **Media API — Standalone external app (localhost dev)** — the same configuration with localhost origins baked in (app at `http://localhost:5173`, the pinned Vite dev port, against a tenant at `https://localhost:5001`), for local development. Apply **Media API — Bearer/PKCE** first, and don't use it in production: run **Media API — Standalone external app** with your own origins instead.

## File operations

The gallery supports the following operations on files:

- **Upload** — Upload files via the upload button or drag-and-drop onto the file list area.
- **Rename** — Rename a single file via its context menu.
- **Move** — Move one or more selected files to another folder via the context menu. Files can also be moved by dragging them onto a folder in the tree.
- **Copy** — Copy a single file to another folder via its context menu.
- **Delete** — Delete one or more selected files. A confirmation dialog is shown before deletion.
- **Download** — Download a single file via its context menu.

## Folder management

- **Create subfolder** — Right-click a folder in the tree to create a subfolder.
- **Delete folder** — Right-click a folder to delete it. The root folder cannot be deleted.
- **Breadcrumb navigation** — Navigate the folder hierarchy via the breadcrumb bar.

## Search, sort, and pagination

- **Search** — Filter the file list by name using the search bar.
- **Sort** — Sort by name, size, MIME type, or last modified date in ascending or descending order.
- **Pagination** — The file list is paginated. Page size can be configured via the settings popover.

## Display modes

The gallery opens in the **list view** by default: a table showing a file-type icon, name, last modified date and size, without downloading or rendering the media files themselves. The toolbar toggle switches to the **grid view**, which renders thumbnails for images (other file types show an icon with the file extension). The chosen view and the thumbnail size (from the settings popover) are persisted in the browser (per device/profile) using local storage.

### Disabling thumbnails

The grid (thumbnails) view can be disabled site-wide, e.g. for security or performance reasons, with the `DisableThumbnails` option in the [`OrchardCore:Media` configuration](README.md#configuration) section of `appsettings.json`:

```json
{
  "OrchardCore": {
    "Media": {
      "DisableThumbnails": true
    }
  }
}
```

When enabled, the gallery always uses the list view: the grid/list toggle and the thumbnail size setting are hidden, and any grid view preference persisted from a previous session is ignored. The default is `false`.

The option applies to every media browsing surface: the Media Library admin page, the media picker modal opened from media fields and from the HTML/Markdown editors, and the media field gallery editor (whose own grid/list toggle is hidden and locked to the list view as well).

## Storage information

The storage info popover (accessible from the toolbar) displays information about the configured storage provider:

- Storage provider name
- Available storage space
- Hierarchical namespace support
- Atomic move support
- SignalR and TUS feature status

## Upload behavior

`POST api/media/Upload` accepts the destination folder in the `path` query parameter. If the parameter is missing, the endpoint uses the `path` field from the multipart form. To upload to the library root, send `?path=` or omit `path` from both the query and the form.

### File size validation

The `MaxFileSize` setting is enforced at multiple layers:

1. **Client-side** — Files exceeding the limit are rejected before upload begins, with a localized error message.
2. **ASP.NET Core** — The `MediaSizeLimitAttribute` configures both Kestrel's `MaxRequestBodySize` and the form `MultipartBodyLengthLimit` to match `MaxFileSize`.
3. **TUS protocol** — When TUS is enabled, `MaxAllowedUploadSizeInBytesLong` is set to `MaxFileSize`.

:::warning

When hosting behind IIS, you must also configure `maxAllowedContentLength` in `web.config` to match or exceed `MaxFileSize`. If the IIS limit is lower, uploads will be rejected by IIS before reaching the application. A warning is logged at startup when this mismatch is detected. See [IIS Request Limits](https://docs.microsoft.com/en-us/iis/configuration/system.webserver/security/requestfiltering/requestlimits/) for details.

:::

### File extension validation

The `AllowedFileExtensions` setting is enforced both client-side and server-side. Extensions configured in `RestrictedFileExtensions` additionally require the `UploadRestrictedMedia` permission. The Media Gallery receives the effective list for the current user, while the server remains authoritative for regular, API, and TUS uploads.

Field-level extension settings intersect with the effective global list and can only further restrict uploads. They cannot make a globally disallowed or permission-gated extension uploadable.

### Concurrent uploads

When uploading multiple files, the Media Library uploads each file as a separate request with a maximum of **5 concurrent uploads**. Files beyond this limit are queued and uploaded as previous uploads complete. This prevents overwhelming the server while still allowing efficient batch uploads.

## TUS resumable uploads {#tus-resumable-uploads-orchardcoremediatus}

**Feature ID:** `OrchardCore.Media.Tus`

The TUS feature enables resumable file uploads using the [TUS protocol](https://tus.io/). When enabled, it replaces the default upload mechanism, allowing uploads to be paused, resumed, and recovered after network interruptions.

To enable, activate the **Media TUS Uploads** feature in the admin panel.

When TUS is enabled:

- Files are uploaded in configurable chunks (default 5 MB, controlled by `MaxUploadChunkSize`).
- Uploads can be paused and resumed from the upload toast.
- Interrupted uploads automatically resume from where they left off using fingerprint-based tracking in the browser's localStorage.
- The `MaxFileSize` limit is enforced by the TUS server.

The TUS endpoint is available at `/api/media/tus`.

:::warning

TUS stores partial upload data on local disk by default. In multi-instance deployments, you must ensure that all upload chunks for a given file reach the same server instance. This can be achieved by configuring the temporary file location (`OrchardCore:TempDirectory:Path`) to a **shared filesystem** path accessible from all instances, or by enabling **sticky sessions** (session affinity) on your load balancer. Without this, a chunked upload that spans multiple instances will fail because the second instance cannot find the partial file created by the first.

:::

When Azure Media Storage or Amazon Media Storage is enabled and configured, TUS stores partial upload data in its container or bucket instead. Without a valid configuration, TUS keeps using the local disk.

To configure a shared temporary file location (used by TUS and all other temporary files):

```json
{
  "OrchardCore": {
    "TempDirectory": {
      "Path": "/mnt/shared/temp"
    }
  }
}
```

For Docker deployments, set `Path` to a path inside a shared volume:

```json
{
  "OrchardCore": {
    "TempDirectory": {
      "Path": "/app/data/temp"
    }
  }
}
```

```yaml
# docker-compose.yml
services:
  app:
    volumes:
      - tus-uploads:/app/data/TusUploads

volumes:
  tus-uploads:
    # For multi-instance, use a shared volume (NFS, Azure File Share, EFS)
```

Alternatively, configure sticky sessions on your load balancer instead of a shared filesystem:

- **Azure App Service** — Enable ARR Affinity in Configuration > General settings.
- **Nginx** — Use `sticky cookie` directive (requires nginx-sticky-module or NGINX Plus).
- **HAProxy** — Use `cookie SERVERID insert indirect nocache` in the backend configuration.
- **AWS ALB** — Enable stickiness on the target group.

:::note

Sticky sessions ensure all chunks reach the same instance, but if that instance goes down mid-upload, the partial file is lost and the upload must restart from scratch. A shared filesystem provides better resilience since any instance can continue the upload if the original instance becomes unavailable.

:::

## SignalR real-time updates {#signalr-real-time-updates-orchardcoremediasignalr}

**Feature ID:** `OrchardCore.Media.SignalR`

The SignalR feature enables real-time media updates. When enabled, changes to media files and folders (uploads, renames, moves, deletes) are broadcast to all connected clients. This keeps the Media Gallery in sync across multiple browser tabs and users.

To enable, activate the **Media SignalR** feature in the admin panel. This feature depends on the reusable **`OrchardCore.SignalR`** feature, which provides the SignalR services, client resources, and the `SignalR` authorization policy shared by any module that hosts a hub. The media hub accepts both the standard application cookie used by signed-in site users and API access tokens used by headless clients. If headless clients connect with `access_token`, you **must** enable the **OpenID Token Validation** feature (`OrchardCore.OpenId.Validation`).

For multi-instance deployments, a backplane is required. The backplane is provided by the reusable SignalR module and applies to every hub in the tenant, so the same two features cover the Media Gallery and any other SignalR-based feature:

- **`OrchardCore.SignalR.Azure`** — Uses Azure SignalR Service as the backplane.
- **`OrchardCore.SignalR.Redis`** — Uses Redis as the backplane.

### Backplane configuration

The Redis backplane reuses the same connection string as the `OrchardCore.Redis` module (`OrchardCore:Redis:Configuration`), so a single Redis instance can serve the backplane and the other Redis-backed features (cache, lock, Data Protection):

```json
{
  "OrchardCore": {
    "Redis": {
      "Configuration": "your-redis-host:6379,password=...,ssl=true"
    }
  }
}
```

The Azure SignalR Service backplane is configured with its own connection string:

```json
{
  "OrchardCore": {
    "SignalR": {
      "Azure": {
        "ConnectionString": "Endpoint=https://<your-service>.service.signalr.net;AccessKey=...;Version=1.0;",
        "ApplicationName": "OrchardCore"
      }
    }
  }
}
```

Set `ApplicationName` to a unique value when multiple Orchard Core deployments share the same Azure SignalR Service. Orchard Core automatically appends a stable tenant identifier.

If a backplane feature is enabled but its connection string is missing, a warning is logged at startup and SignalR keeps working in single-instance (in-memory) mode — updates then only reach clients connected to the same instance.

## Multi-instance deployment

To fully scale the Media Library across multiple application instances, the following components must be configured:

| Component | Purpose | Configuration |
|---|---|---|
| **SignalR backplane** | Broadcast real-time updates across instances | Enable `OrchardCore.SignalR.Azure` or `OrchardCore.SignalR.Redis` |
| **Sticky sessions** or **shared TUS path** | Ensure TUS upload chunks are accessible across instances | Configure session affinity on your load balancer, or set `OrchardCore:TempDirectory:Path` to a shared filesystem |
| **Shared media storage** | Store media files accessible from all instances | Configure Azure Blob Storage, Amazon S3, or a shared filesystem |
| **Shared Data Protection keys** | Let cookies, antiforgery tokens, and bearer tokens issued by one instance be validated by another | Enable `OrchardCore.Redis.DataProtection`, or configure Azure Blob key storage via `OrchardCore.DataProtection.Azure` |

:::note

Without a SignalR backplane, real-time updates only work within a single instance. Without sticky sessions (or a shared temp filesystem), TUS resumable uploads may fail when chunks are routed to different instances. Standard (non-TUS) uploads are not affected since each file is uploaded in a single request.

:::

:::warning

Sharing the Data Protection key ring is not optional once you scale out — it affects both authentication modes. The admin cookie and the antiforgery token (cookie mode) and the OAuth2 access tokens issued by the tenant's OpenID Connect server (bearer mode, which uses OpenIddict's Data Protection token format) are all encrypted with the instance's key ring. With per-instance keys, a token or cookie minted by one instance is rejected by the next with a `401`, which surfaces as intermittent gallery failures behind a round-robin load balancer.

:::

### Reference configuration (Redis)

A single Redis instance can carry the whole cross-instance coordination load. Enable the **`OrchardCore.Redis`**, **`OrchardCore.Redis.DataProtection`**, and **`OrchardCore.SignalR.Redis`** features, and configure:

```json
{
  "OrchardCore": {
    "Redis": {
      "Configuration": "your-redis-host:6379,password=...,ssl=true"
    },
    "TempDirectory": {
      "Path": "/mnt/shared/temp"
    }
  }
}
```

This gives you the SignalR backplane, a shared Data Protection key ring, and Redis-backed cache/lock, leaving only media storage (blob/S3/shared filesystem) and the shared TUS path (or sticky sessions) to provision. TUS chunk data itself is filesystem-based and is not stored in Redis.

## Media field editor types

The `MediaField` supports three editor types, configurable per field instance:

### Standard (picker)

The default editor. Users select media from the Media Library via a picker modal. No direct upload is available from the field — files must already exist in the Media Library.

### Attached

Users upload files directly from the field via a file input or drag-and-drop. Uploaded files are stored in a temporary folder and moved to the final location when the content item is published. Supports TUS resumable uploads when the TUS feature is enabled.

### Gallery

A gallery-oriented editor with card and list views. Users select media from the Media Library via a picker modal. Supports reordering items via drag-and-drop.

## Videos

This video gives an overview of how Orchard Core manages the files of your site.

<!-- video:media-overview -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/rZ8-gT1Rcxg" title="Media: Manage the Files of Your Site" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video uploads, organizes and reuses files in the media library.

<!-- video:media-library-basics -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/96HKBh1upho" title="Media Library: Upload, Organize and Reuse Files" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video attaches images and files to content items with the Media field.

<!-- video:media-field -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/5wbolSzAOpg" title="Media Field: Attach Images and Files to Content" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video resizes and crops images the same way everywhere with media profiles.

<!-- video:media-profiles -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/kobmZSw_z_w" title="Media Profiles: Resize and Crop Images Consistently" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video goes through the media options, the allowed file types and the media API.

<!-- video:media-settings -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/8UT6FKmFhSo" title="Media Settings: Options, Allowed Files and the Media API" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video covers web-friendly file names, resumable uploads and live updates of the media library.

<!-- video:media-uploads -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/GPew_nIP47o" title="Media Uploads: Slugified Names, Resumable Uploads and Live Updates" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video resizes images, builds asset URLs and uses the media tag helpers in templates.

<!-- video:media-in-templates -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/aGWXBEQEa-0" title="Media in Templates: Image Resizing, Asset URLs and Tag Helpers" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
