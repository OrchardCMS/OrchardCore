# Media (`OrchardCore.Media`)

The Media module provides a UI to upload and organize binary files that can be used while creating content.

The media-processing liquid filters can also create custom sized images.

## HTML filters

The following filters allow for media manipulation:

### `asset_url`

Returns the URL of a media file, based on its location in the media library.

#### Input

`{{ 'animals/kittens.jpg' | asset_url }}`

or when using your added content

`{{ Model.ContentItem.Content.YourContentType.YourMediaField.Paths.first | asset_url }}`

#### Output

`/media/animals/kittens.jpg`

### `img_tag`

Renders an `<img src />` HTML tag.

#### img_tag Input

`{{ 'animals/kittens.jpg' | asset_url | img_tag }}`

#### img_tag Output

`<img src="~/media/animals/kittens.jpg" />`

#### Options

You can add as many html attributes as you want with the img_tag.
`{{ 'animals/kittens.jpg' | asset_url | img_tag: alt: 'kittens', class: 'kittens black', data_order: some_var }}`

## Image resizing filters

### `resize_url`

Convert the input URL to create a resized image with the specified size arguments.

#### resize_url Input

`{{ 'animals/kittens.jpg' | asset_url | resize_url: width:100, height:240 | img_tag }}`

#### resize_url Output

`<img src="~/media/animals/kittens.jpg?width=100&height=240" />`

#### Arguments

Refer [Query string tokens](#query-string-tokens) to understand the valid values for a width or height command,
and when a query string must utilize a token.

!!! note
    You cannot mix named and indexed arguments. If any of the arguments is named, all arguments must be named.

#### `width` (or first argument)

The width of the new image. One of the allowed values.

#### `height` (or second argument)

The height of the new image. One of the allowed values.

#### `mode` (or third argument)

The resize mode.

##### `pad`

Pads the resized image to fit the bounds of its container.  
If only one dimension is passed, the original aspect ratio will be maintained.

##### `boxpad`

Pads the image to fit the bounds of the container without resizing the original source.  
When downscaling, performs the same functionality as `pad`.

##### `max` (Default)

Constrains the resized image to fit the bounds of its container maintaining the original aspect ratio.

##### `min`

Resizes the image until the shortest side reaches the given dimension. Upscaling is disabled in this mode and the original image will be returned if attempted.

##### `stretch`

Stretches the resized image to fit the bounds of its container.

##### `crop`

Resizes the image using the same functionality as `max` then removes any image area falling outside the bounds of its container.

#### mode Input

`{{ 'animals/kittens.jpg' | asset_url | resize_url: width:100, height:240, mode:'crop' }}`

#### mode Output

`<img src="~/media/animals/kittens.jpg?width=100&height=240&rmode=crop" />`

#### `quality` (or fourth argument)

The quality used when compressing the image.

!!! note
    The quality argument is only supported for `JPG` and `WebP` images, but can be combined with the `format` argument to convert to one of them

#### `format` (or fifth argument)

The image format to use when processing the output of an image.

Supported formats include `gif`, `jpg`, `png`, and `webp`.

Can be combined with the `quality` argument to convert an image to a `JPG` and reduce the quality.

#### quality/format Input

`{{ 'animals/kittens.jpg' | asset_url | resize_url: width:100, height:240, mode:'crop', quality: 50, format:'jpg' }}`

#### quality/format Output

`<img src="~/media/animals/kittens.jpg?width=100&height=240&rmode=crop&quality=50&format=jpg" />`

### `anchor` (or sixth argument)

The anchor of the new image.

#### anchor Input

```
{% assign anchor = Model.ContentItem.Content.Blog.Image.Anchors.first %}
{{ 'animals/kittens.jpg' | asset_url | resize_url: width:100, height:240, mode:'crop', anchor:anchor }}
```

#### anchor Output

`<img src="~/media/animals/kittens.jpg?width=100&height=240&rmode=crop&rxy=0.5,0.5" />`

### `bgcolor` (or seventh argument)

The background color of the new image when `mode` is `pad` or `boxpad`. Examples of valid values: `white`, `transparent`, `ffff00`, `ffff0080`, `128,64,32` and `128,64,32,16`. The default is white.

#### `bgcolor` Input

```
{{ 'animals/kittens.jpg' | asset_url | resize_url: width:100, height:240, mode:'pad', bgcolor:'white' }}
```

#### `bgcolor` Output

`<img src="~/media/animals/kittens.jpg?width=100&height=240&rmode=pad&bgcolor=white" />`

### `profile` (named argument)

A [Media Profile](#media-profiles) can be specified as a named argument to provide preset formatting commands.

#### `profile` Input

`{{ 'animals/kittens.jpg' | asset_url | resize_url: profile : 'medium' }}`

#### `profile` Output

`<img src="~/media/animals/kittens.jpg?width=240&height=240" />`

### `append_version`

Appends a version hash for an asset. Can be piped together with the other media filters.

#### version Input

`{{ 'animals/kittens.jpg' | asset_url | append_version | img_tag }}`

#### version Output

`<img src="~/media/animals/kittens.jpg?v=Ailxbj_jQtYc9LRXKa21DygRzmQqc3OfN1XxSaQ3UWE" />`

## Razor Helpers

!!! note
    When using tag helpers in Razor, you must take a direct reference to the `OrchardCore.Media` NuGet package in each theme or module that uses the tag helpers. This is not required when using Liquid.

To obtain the correct URL for an asset, use the `AssetUrl` helper extension method on the view's base `Orchard` property, e.g.:

`@Orchard.AssetUrl(Model.Paths[0])`

To obtain the correct URL for a resized asset use `AssetUrl` with the optional width, height and resizeMode parameters, e.g.:

`@Orchard.AssetUrl(Model.Paths[0], width: 100 , height: 240, resizeMode: ResizeMode.Crop)`

To obtain the correct URL for a resized asset use `AssetUrl` with the optional `width`, `height`, `resizeMode`, `quality` and `format` parameters, e.g.:

`@Orchard.AssetUrl(Model.Paths[0], width: 100 , height: 240, resizeMode: ResizeMode.Crop, quality: 50, format: Format.Jpg)`

To obtain the correct URL for a resized asset use `AssetUrl` with the optional `width`, `height`, `resizeMode` and `bgcolor`, e.g.:

`@Orchard.AssetUrl(Model.Paths[0], width: 100 , height: 240, resizeMode: ResizeMode.Pad, bgcolor: "white")`

To append a version hash for an asset use `AssetUrl` with the append version parameter, e.g.:

`@Orchard.AssetUrl(Model.Paths[0], appendVersion: true)`

or with resizing options as well, noting that the version hash is based on the source image

`@Orchard.AssetUrl(Model.Paths[0], width: 100 , height: 240, resizeMode: ResizeMode.Crop, appendVersion: true)`

To use a [Media Profile](#media-profiles), use the `AssetProfileUrlAsync` helper extension method on the view's base `Orchard` property, e.g.:

`@await Orchard.AssetProfileUrlAsync(Model.Paths[0], "medium")`

To use [Image Anchors](#image-anchors), use the `GetAnchors` helper extension method on the media field, e.g.:

`@await Orchard.AssetUrl(Model.Paths[0], , width: 100 , height: 240, resizeMode: ResizeMode.Crop, @Model.Field.GetAnchors()[0])`

### Razor image resizing tag helpers

To use the image tag helpers, add `@addTagHelper *, OrchardCore.Media` to `_ViewImports.cshtml`, and take a direct reference to the `OrchardCore.Media` NuGet package.

`asset-src` is used to obtain the correct URL for the asset and set the `src` attribute. Width, height, resize mode, quality and format can be set using `img-width`, `img-height`, `img-resize-mode`, `img-quality`, and `img-format` respectively. e.g.:

`<img asset-src="Model.Paths[0]" alt="..." img-width="100" img-height="240" img-resize-mode="Crop" img-quality="50" img-format="Jpg" />`

Alternatively the Asset URL can be resolved independently and the `src` attribute used:

`<img src="@Orchard.AssetUrl(Model.Paths[0])" alt="..." img-width="100" img-height="240" img-resize-mode="Crop" img-quality="50" img-format="Jpg" />`

When resize mode is `pad` or `boxpad`, the background color can be set using `img-bgcolor`, e.g.:

`<img asset-src="Model.Paths[0]" alt="..." img-width="100" img-height="240" img-resize-mode="Pad" img-bgcolor="white" />`

To use a [Media Profile](#media-profiles) set the `asset-src` property and the `img-profile` attribute.

`<img asset-src="Model.Paths[0]" alt="..." img-profile="medium" />`

You can optionally include more formatting information, or override the profiles properties.

`<img asset-src="Model.Paths[0]" alt="..." img-profile="medium" img-quality="50" img-format="Jpg" />`

To use a [Media Text](#media-text) set the `alt` attribute.

`<img asset-src="Model.Paths[0]" alt="@Model.MediaTexts[0]" />`

To use a [Image Anchor](#image-anchors) set the `asset-src` property and the `img-anchor` attribute.

`<img asset-src="Model.Paths[0]" alt="..." img-width="100" img-height="240" img-profile="medium" img-anchor="@Model.GetAnchors()[0]" />`

### Razor append version

`asp-append-version` support is available on the OrchardCore tag helpers and MVC tag helpers.

`<img asset-src="Model.Paths[0]" alt="..." asp-append-version="true" />`

Alternatively the Asset URL can be resolved independently and the `src` attribute used:

`<img src="@Orchard.AssetUrl(Model.Paths[0])" alt="..." asp-append-version="true" />`

Or when using the MVC tag helpers and the image is resolved from static assets, i.e. wwwroot

`<img src="/favicon.ico" asp-append-version="true"/>`

> The Razor Helper is accessible on the `Orchard` property if the view is using Orchard Core's Razor base class, or by injecting `OrchardCore.IOrchardHelper` in all other cases.

### Razor Anchor Tag Helper

The `AnchorTagHelper` in the Media module allows you to generate links (`<a>`) to files in the Media Library using logical paths, automatically resolving the correct URL.


`asset-href` attribute is used to specify a logical path in the Media Library. It will be converted to a public `href` URL at render time, e.g.:

`<a asset-href="demo/site-gusta-la-oscuridad-Libro.png" class="btn btn-link btn-sm view-button">View</a>`

Rendered HTML:

`<a href="/media/demo/site-gusta-la-oscuridad-Libro.png?v=-xU7_qsnn4HeHXjHT1gPmep-7Ik68F_ZKYcNO9ChXXg" class="btn btn-link btn-sm view-button"> View </a>`

`target` defines where the link will open. By default, it behaves like a normal `<a>` tag (`_self`), but you can set `_blank` to open in a new tab, e.g.:

`<a href="demo/site-gusta-la-oscuridad-Libro.png?v=-xU7_qsnn4HeHXjHT1gPmep-7Ik68F_ZKYcNO9ChXXg" target="_blank" class="btn btn-link btn-sm view-button"> View </a>`

Rendered HTML:

`<a href="/media/demo/site-gusta-la-oscuridad-Libro.png?v=-xU7_qsnn4HeHXjHT1gPmep-7Ik68F_ZKYcNO9ChXXg" target="_blank" class="btn btn-link btn-sm view-button"> View </a>`

!!! note
    - The generated URL includes a version query string for cache busting.
    - You can use standard HTML attributes like `class`, `target`, `rel`, etc.


## Deployment Step Editor

Keep these things in mind when working with the deployment step editor:

- Selecting "Include all media." will ensure that all media is added to the package when this deployment plan executes, regardless of what you see here now.
- Selecting a file will ensure that only that file is added to the package when this deployment plan executes, regardless of what you see here now.
- Selecting a directory will ensure that all the files in that directory at the time this deployment plan executes, are added to the package during execution, regardless of what you see here now.
- Selecting all files in a directory will ensure that only those files are added to the package when this deployment plan executes, even if at that time, that directory has more files than what you see here now.

## Configuration

The following configuration values are used by default and can be customized:

```json
{
  "OrchardCore": {
    "Media": {
      // The accepted sizes for custom width and height.
      // When the 'UseTokenizedQueryString' is True (default) all sizes are valid.
      "SupportedSizes": [
        16,
        32,
        50,
        100,
        160,
        240,
        480,
        600,
        1024,
        2048
      ],
      // The number of days to store images in the browser cache.
      // NB: To control cache headers for module static assets, refer to the Orchard Core Modules Section.
      "MaxBrowserCacheDays": 30,
      // The number of days to store secure media files in the browser cache.
      // Set to 0 (default) to disable caching secure files.
      "MaxSecureFilesBrowserCacheDays": 0,
      // The number of days a cached resized media item will be valid for, before being rebuilt on request.
      "MaxCacheDays": 365,
      // The maximum size of an uploaded file in bytes. 
      // NB: You might still need to configure the limit in IIS (https://docs.microsoft.com/en-us/iis/configuration/system.webserver/security/requestfiltering/requestlimits/)
      "MaxFileSize": 30000000,
      // A CDN base URL that will be prefixed to the request path when serving images.
      "CdnBaseUrl": "https://your-cdn.com",
      // The path used when serving media assets.
      "AssetsRequestPath": "/media",
      // The relative subdirectory used to store media assets inside the tenant's data directory.
      "AssetsPath": "Media",
      // Whether to use a token in the query string to prevent disc filling.
      "UseTokenizedQueryString": true,
      // The list of file extensions that require the standard media upload permissions.
      "AllowedFileExtensions": [
        // Images
        ".jpg",
        ".jpeg",
        ".png",
        ".gif",
        ".ico",
        // Documents
        ".pdf",
        // Portable Document Format; Adobe Acrobat
        ".doc",
        // Microsoft Word Document
        ".docx",
        ".ppt",
        // Microsoft PowerPoint Presentation
        ".pptx",
        ".pps",
        ".ppsx",
        ".odt",
        // OpenDocument Text Document
        ".xls",
        // Microsoft Excel Document
        ".xlsx",
        ".csv",
        // Comma-Separated Values
        ".psd",
        // Adobe Photoshop Document

        // Audio
        ".mp3",
        ".m4a",
        ".ogg",
        ".wav",
        // Video
        ".mp4",
        // MPEG-4
        ".m4v",
        ".mov",
        // QuickTime
        ".wmv",
        // Windows Media Video
        ".avi",
        ".mpg",
        ".ogv",
        // Ogg
        ".3gp",
        // 3GPP
        ".webm"
      ],
      // The list of file extensions that also require the UploadRestrictedMedia permission.
      "RestrictedFileExtensions": [
        ".css",
        ".js",
        ".svg"
      ],
      // The Content Security Policy to apply to assets served from the media library.
      "ContentSecurityPolicy": "default-src 'self'; style-src 'unsafe-inline'",
      // The maximum chunk size when uploading files in bytes. If 0, no chunked upload is used. This is useful to work around request size limitations of a hosting environment.
      "MaxUploadChunkSize": 104857600,
      // The lifetime of temporary files created during upload. Defaults to 1 hour.
      "TemporaryFileLifetime": "01:00:00",
      // Disables the thumbnails (grid) view in the media gallery, e.g. for security or performance
      // reasons. When enabled, the gallery always uses the list view and hides the grid/list toggle.
      "DisableThumbnails": false
    }
  }
}
```

`MaxFileSize` is the maximum size of an individual upload, in bytes. The admin media library
and media field editors pass the tenant's configured value to the uploader, including galleries
opened by media fields and HTML/Markdown editors. Files larger than a positive limit are rejected
locally with a validation notification without starting an upload; files exactly at the limit
pass this client-side size check. This applies to regular and resumable gallery uploads.
Existing file-extension restrictions still apply, and server-side validation remains authoritative.

For a standalone media gallery, set the optional numeric `maxFileSize` property in its
`config.json` to the same byte limit as the tenant's `Media:MaxFileSize`, for example:

```json
{
  "orchardBaseUrl": "https://cms.example.com/",
  "maxFileSize": 30000000
}
```

Keep this value aligned with the tenant configuration. An absent or nonpositive `maxFileSize`
disables only the client-side size limit; it does not bypass server-side validation.

### Media storage location

`AssetsPath` is relative to the current tenant's data directory, which defaults to `App_Data/Sites/{tenant}`.
The default value `Media` therefore stores files in `App_Data/Sites/{tenant}/Media`. Nested directories such as
`Assets/Media` are supported, and both `/` and `\` can be used as separators.

Absolute paths, drive prefixes (including drive-relative paths such as `C:Media`), empty paths or segments,
and segments ending in a dot or space (including `.` and `..`) are rejected. A trailing directory separator is
allowed. Invalid configuration fails Media options validation instead of exposing another tenant's data or
the application directory through the media store or static file provider.

To relocate tenant data to another volume, configure the host's application data location (for example, with
the `ORCHARD_APP_DATA` environment variable) rather than using an absolute path or traversal in `AssetsPath`.

### Temporary upload storage location

When files are uploaded, in-progress data (chunked uploads, resumable TUS uploads) is written to a temporary
directory before being committed to the media store. By default this lives under the operating system temporary
directory (`Path.GetTempPath()`), whose available space is often limited. When many users upload large files at the
same time this can exhaust the temporary volume.

The base location is configurable through the framework-level `OrchardCore:TempDirectory` section, so you can point
temporary storage at a larger or shared volume (such as a mounted Azure Files or AWS EFS/FSx share). This setting
applies to all temporary file consumers, not just media. See [Temporary File Storage](../../core/temporary-file-storage.md)
for configuration, mount instructions, and how to consume `ITempDirectoryProvider` from your own code.

`AllowedFileExtensions` and `RestrictedFileExtensions` are case-insensitive and must not overlap. An overlap causes Media options validation to fail when the tenant starts. Extensions in neither list are rejected.

Configuration arrays replace the defaults rather than extending them. When setting either extension array, include every extension that should remain available in that category.

Users need the existing media upload and folder permissions for all uploads. They additionally need `UploadRestrictedMedia` for extensions in `RestrictedFileExtensions`. The Media Gallery publishes the effective extension list for the current user, and the server enforces the same policy for regular uploads, API copy/rename operations, remote publishing, and TUS uploads, including completion.

!!! warning
    Permission-gating risky or active file types is defense in depth, not file sanitization. Validate file contents separately, use a restrictive content security policy, and configure the web server and storage provider appropriately for the file types you accept.

### Recipe media imports

Recipe media imports are trusted system operations and do not use an ambient HTTP user. They may import extensions from either configured list, but extensions absent from both lists are rejected.
The `TargetPath` (or its `Path` alias) must be a relative file path within the media store. Rooted paths,
drive prefixes, empty segments, and segments ending in a dot or space (including `.` and `..`) are rejected
before any source is read or file is overwritten. This applies equally to `Base64`, `SourcePath`, and `SourceUrl`
imports. Valid imports can overwrite existing media files, but cannot target application assemblies or files
outside the tenant's media directory.

To configure the `StaticFileOptions` in more detail, including event handlers, for the Media Library `StaticFileMiddleware` apply:

```
services.PostConfigure<MediaOptions>(o => ...);
```

On-demand image resizing is performed by a built-in middleware backed by an `IImageProcessingEngine` service. Resized images are produced by that engine and stored through an `IResizedImageCache` implementation, so no additional middleware configuration is required.

The default filesystem resized image cache stores files under `<web root>/<tenant name>/media-cache`. If the host has no web root, it uses `wwwroot` under the content root instead. Cache directories are created when an image is cached, so an empty `wwwroot` directory does not need to be included in the published application for this cache.

The same fallback applies to the other per-tenant folders under the web root: the remote media cache of the Azure Blob and Amazon S3 media stores and its cleanup task, the sitemap cache, and the tenant folder deleted when a tenant is removed.

### Image processing engines

The image processing engine is a pluggable service contract (`IImageProcessingEngine`, defined in `OrchardCore.Media.Abstractions`). The middleware parses the validated request into an engine-agnostic `ImageProcessingCommands` instance and hands it to the registered engine, so engines never deal with query strings, tokens or cache keys.

Two engines ship with Orchard Core:

| Engine | Feature | Backed by | Default |
| --- | --- | --- | --- |
| ImageSharp | **Media ImageSharp Image Processing** (`OrchardCore.Media.ImageSharp`) | [SixLabors.ImageSharp](https://github.com/SixLabors/ImageSharp), a fully managed library | Yes |
| NetVips | **Media NetVips Image Processing** (`OrchardCore.Media.NetVips`) | [NetVips](https://github.com/kleisauke/net-vips), a managed binding over the native [libvips](https://www.libvips.org/) library | No |

The `OrchardCore.Media` feature depends on the ImageSharp feature, which registers the default engine. To use NetVips instead, enable the **Media NetVips Image Processing** feature; it replaces the default engine registration. The native libvips binaries are provided by the `NetVips.Native` package for the common runtimes. If you publish for a runtime that is not covered by the default native package, add the matching `NetVips.Native.<rid>` package to your web project.

The two engines give different results in these cases:

| Case | ImageSharp | NetVips |
| --- | --- | --- |
| An image smaller than the requested size, in the `max` and `pad` modes, or in the `crop` mode without an anchor | Enlarged | Kept at its original size |
| The `min` mode | The shortest side reaches the given dimension | Fits inside the given dimensions, like `max` |
| Animated GIF and WebP | All frames are kept | Only the first frame is kept |
| CMYK JPEG resized to JPEG | Stays CMYK | Converted to sRGB |

!!! note
    ImageSharp checks for a [Six Labors license](https://sixlabors.com/pricing/) when building a project that references the `SixLabors.ImageSharp` package directly. The `OrchardCore.Media.ImageSharp` project includes an assembly-scoped community license, so neither building Orchard Core from source nor referencing the Orchard Core packages requires a license. A project of your own that references `SixLabors.ImageSharp` directly, for instance to implement a custom engine, needs its own license.

    If you publish a module as a NuGet package and pin the version of `SixLabors.ImageSharp` with `CentralPackageTransitivePinningEnabled`, don't set `PrivateAssets="none"` on the reference to an Orchard Core package that depends on it, such as `OrchardCore.Media`. The applications that use your package would need a license.

To provide your own engine, implement `IImageProcessingEngine` and replace the registration from the startup of a feature that depends on `OrchardCore.Media`, so it runs after the default engine is registered:

```csharp
services.Replace(ServiceDescriptor.Singleton<IImageProcessingEngine, MyImageProcessingEngine>());
```

### Supported output formats

Both engines support resizing to `jpg`/`jpeg`, `png`, `gif` and `webp`. Any other or unspecified format falls back to JPEG. The `bmp` and `tga` formats are no longer supported.

!!! note
    The Media Library `StaticFileOptions` configuration is separated from the configuration for static files contained in module `wwwroot` folders.

To configure `wwwroot` static file options apply:

```
services.Configure<StaticFileOptions>(o => ...);
```

## Media Gallery

For documentation on the Media Gallery admin UI, including authentication (cookie or bearer/PKCE), file operations, upload behavior, TUS resumable uploads, SignalR real-time updates, multi-instance deployment, and media field editor types, see the [Media Gallery documentation](MediaGallery.md).

## Images pasted in the text editors

The `Wysiwyg` and `Trumbowyg` editors of the `HtmlBodyPart` and the `HtmlField`, and the `Wysiwyg` editor of the
`MarkdownBodyPart` and the `MarkdownField`, upload the images pasted from the clipboard to the `upload/pasted` folder of
the media library, see [Pasted images](../Html/README.md#pasted-images) and
[Markdown](../Markdown/README.md#pasted-images). The uploads use the `api/media/Upload` endpoint, like the uploads of
the media picker:

- They require the permissions of any upload to the folder (see [Manage Media Permissions](#manage-media-permissions)),
  and the antiforgery token of the page in cookie mode, or the access token of the Media API in bearer mode.
- The extension and the size of each image are checked against the Media options, and the error of the server is shown
  under the editor.
- The progress and the errors of the uploads are shown in the upload toast of the media fields, mounted by the
  `media-picker` script the first time an image is uploaded.
- The folder is created by the first upload. Azure Blob Storage and Amazon S3 have no folders: the path of the file holds
  the folder.
- The files are named `pasted-{guid}.{extension}`, and stay in the media library when the content item isn't saved.

The media picker configuration of these editors is rendered by the `MediaPickerConfig` shape of this module.

## Media Profiles

Media profiles allow you to define preset image resizing and formatting commands.

You can create a media profile from the **Media → Profiles** menu.

When specifying a media profile with either the Liquid, Razor helper, or tag helper, you provide the profile name and any additional commands which you want to apply to the media item.

=== "Liquid"

    ``` liquid
    {% resize_url profile: 'medium' %}
    {% resize_url profile: 'medium', mode: 'crop' %}
    ```

=== "Razor"

    ``` html
    @await Orchard.AssetProfileUrlAsync(Model.Paths[0], "medium");
    @await Orchard.AssetProfileUrlAsync(Model.Paths[0], "medium", resizeMode: ResizeMode.Crop);
    ```

=== "Tag"

    ``` html
    <img asset-src="Model.Paths[0]" img-profile="medium" />
    <img asset-src="Model.Paths[0]" img-profile="medium" img-resize-mode="Crop"/>
    ```

## Media Text

Media text is an optional setting, on by default, on the `MediaField`.

When provided it allows the editor of the field to include a text value for each selected media item.

This can be used for the `alt` tag of an image.

When the setting is enabled the template must read and provide the value to the `img` tag.

The `MediaTexts[]` is kept in sync with the `Paths[]` array and the index for a given path represents the index of a `MediaText` value.

## Image Anchors

Image anchors are an optional setting, off by default, on the `MediaField`.

When enabled they allow a media field to provide an anchor point, or x and y value for use when cropping, or padding the image.

The anchor value provided can be used to specify the center point of a crop or pad.

When the setting is enabled the template must read and provide the value to the resizing helpers or filters.

The `Anchors[]` is a less well known property of a `MediaField` and can be accessed via the `GetAnchors()` extension, or directly.

=== "Liquid"

    ``` liquid
    {% assign anchor = Model.ContentItem.Content.Blog.Image.Anchors.first %}
    ```

=== "Razor"

    ``` html
    var anchors = @Model.Field.GetAnchors();
    var anchors = (Anchor[])Model.ContentItem.Content.Blog.Image.Anchors.ToObject<Anchor[]>();
    ```

The `Anchors[]` is kept in sync with the `Paths[]` array and the index for a given path represents the index of a `Anchor` value.

## Query string tokens

When resizing images, the query string command values are, by default, signed with an HMAC signature that is unique to the tenant.

This prevents prevent malicious clients from creating too many variations of the same image.

If the `UseTokenizedQueryString` is set to `false` the following features will be removed.

- Cache busting, or query string versioning.
- Anchors.
- The width or height must match a value from the `SupportedSizes` configuration.
- Background color.

When the query string is signed with a token any width, height value may be used.

`<img src="/media/kittens.jpg?width=101&height=241&token=0J3hyv6jIPEsSdlvTCrf30fIdygkpmrF6mphqgYQyas%3D">`

!!! note
    Prior to tokens the width or height values are limited to `16`, `32`, `50`, `100`, `160`, `240`, `480`, `600`, `1024`, `2048`.

## Media Content Search

Media can be optionally indexed for search as well if files are referenced via Media Fields. The following data can be indexed for each file referenced from a Media Field:

- Media Text
- Text extracted from additional file formats when the corresponding indexing feature is enabled

File extraction is available through explicit features:

- `OrchardCore.Media.Indexing.Pdf` for `.pdf`
- `OrchardCore.Media.Indexing.Text` for `.txt` and `.md`
- `OrchardCore.Media.Indexing.OpenXML` for `.docx` and `.pptx`

Enable the feature that corresponds to the file types you want to extract and index.

!!! note
    Standalone files, i.e. files that are just uploaded to the Media Library but never referenced from a content item via a Media Field, can't be indexed.

!!! note
    You need an indexing implementation enabled for Media Indexing and search to work. The below guide assumes you're using [Lucene](../Lucene/README.md).

To set up indexing for Media do the following:

1. For each Media Field open the field's editor from under the given content type's or content part's editor, and tick "Include this element in the index", and tick both "Stored" and "Analyzed".
2. When a content item of that type is published next time, Media content will be indexed as well. Check the name of the new Lucene field. You can do this by running a Lucene query for the given content type (can be done from the admin from under Search, Run Lucene Query): You should be able to see two new fields named with the pattern "ContentPart.FieldTechnicalName.MediaText" and "ContentPart.FieldTechnicalName.FileText", e.g. "BlogPost.File.MediaText" and "BlogPost.File.FileText".
3. Configure the new field to be used for search. You can do this from the admin under Search, Settings, Search, and adding the name of the new field under "Default search fields" (arriving at something like "Content.ContentItem.FullText, BlogPost.File.MediaText, BlogPost.File.FileText").
4. Try searching for content only available in the Media Text of selected media files, or referenced PDF files. You should see corresponding results.

## Manage Media Permissions

The Media module uses a small permission hierarchy to distinguish between media library access, folder management, and read-only access.

`ManageMediaContent` is the minimum permission required to open and use the Media Library. If a user does not have this permission, the library cannot be accessed and none of the media actions in the library are available.

The available media permissions are:

| Permission | Description | Notes |
| --- | --- | --- |
| `ManageMediaFolder` | Manage All Media Folders | Grants the broadest media folder management access. Viewing permissions are also implied by it. |
| `ManageOthersMediaContent` | Manage Media For Others | Implied by `ManageMediaFolder`. Lets a user manage media owned by others. |
| `ManageOwnMediaContent` | Manage Own Media | Implied by `ManageOthersMediaContent`. Lets a user manage their own media. |
| `ManageAttachedMediaFieldsFolder` | Manage Attached Media Fields Folder | Implied by `ManageMediaFolder`. Used for files stored under `mediafields/`. |
| `ManageMediaContent` | Manage Media | Minimum permission for opening the Media Library. Implied by `ManageOwnMediaContent` and `ManageAttachedMediaFieldsFolder`. |
| `UploadRestrictedMedia` | Upload media file extensions requiring additional permission | Security-sensitive permission required in addition to the standard media upload and folder permissions for extensions configured in `RestrictedFileExtensions`. Granted to Editors and Administrators by default. |
| `ManageMediaProfiles` | Manage Media Profiles | Controls media profile management. |
| `ViewMediaOptions` | View Media Options | Controls visibility of media options. |
| `ManageAssetCache` | Manage Asset Cache Folder | Controls the media asset cache folder. |
| `ViewMediaContent` | View media content in all folders | Implied by `ManageMediaFolder`. Also acts as the base view permission for Secure Media folders. |
| `ViewRootMediaContent` | View media content in the root folder | Implied by `ViewMediaContent`. |
| `ViewOthersMediaContent` | View others media content | Implied by `ManageMediaFolder`. |
| `ViewOwnMediaContent` | View own media content | Implied by `ViewOthersMediaContent`. |

The `ManageMediaFolder` permission is the broadest media permission and effectively grants all folder access. Because of that, it also implies the view permissions used by Secure Media.

The `ViewMediaContent`, `ViewRootMediaContent`, `ViewOthersMediaContent`, and `ViewOwnMediaContent` permissions are only available when the **Secure Media** feature is enabled.

## Secure Media

The Secure Media feature enhances security and control over media files within the Media module.

!!! warning
    When you enable **Secure Media** for the first time, access changes immediately.

    - Users without newly assigned view permissions lose access to media files.
    - By default, only **Administrators** can view all media.
    - The **Authenticated** role gets `ViewOwnMediaContent` by default, which allows access only to the user's own media.

    After enabling the feature, review and update role permissions in the [Roles module](../Roles/README.md).

When enabled, administrators can assign finer-grained view permissions for the root media folder and each first-level folder within the media root. This allows access to be restricted by folder even inside the Media Library, ensuring that only authorized users can view media files in specific locations.

Additional view permissions are available to control whether users can view their own media files, media files uploaded by others, or both. These are additional permissions on top of `ManageMediaContent`, not a replacement for it.

These view permissions only exist when the **Secure Media** feature is enabled.

Media files attached to content items also adhere to the `ViewContent` permission of the respective content item automatically.

### Handling Unauthorized Access

A middleware component validates access to secure media requests and returns `404 Not Found` for any unauthorized request (including unauthenticated requests). This both restricts access and conceals file existence.

### GraphQL media query

The `mediaAssets` GraphQL query only returns the files and folders the caller can view, with the same permissions as the media URLs. When the **Secure Media** feature is disabled, it returns all of them, except the folders of the users and of the attached media fields, which require the permission to manage these folders.

### Configurable Cache-Control for Secured Files

The `Cache-Control` header for secured files is set to `no-store` by default, preventing their caching. This can be changed with the `MaxSecureFilesBrowserCacheDays` configuration, [see above](#configuration).

### Standard, Gallery, and Attached editors

Media Fields support three common editing patterns with different editing experiences, storage behavior, and authorization behavior.

#### Standard editor

The **Standard** editor is the default editor. It doesn't upload files into a content-item-specific folder. Instead, it lets editors select files that already exist in the Media Library.

When the **Secure Media** feature is enabled, access to those files is governed by media folder permissions such as the root media permission, first-level folder permissions, and the own/others media permissions where applicable.

Use the **Standard** editor when you want multiple content items to reference shared media library assets.

#### Gallery editor

The **Gallery** editor also works with files that already exist in the Media Library instead of uploading them into a content-item-specific folder. It provides a gallery-oriented editing experience that is helpful when editors need to review, reorder, and manage multiple selected media items visually.

Because the stored paths still point to Media Library assets, the **Gallery** editor follows the same **Secure Media** authorization model as the **Standard** editor. Access is still governed by media folder permissions rather than the owning content item's `ViewContent` permission.

Use the **Gallery** editor when you want shared Media Library assets like the **Standard** editor, but with a more visual multi-item gallery editing experience.

#### Attached editor

Unlike the **Standard** and **Gallery** editors, the **Attached** editor uploads files as part of the content item editing flow. Orchard Core stores those files under:

`mediafields/{ContentType}/{ContentItemId}/`

For new uploads, the stored file name is hash-based, while cloned content items copy the files into the cloned item's own `mediafields/{ContentType}/{ContentItemId}/` folder.

When the **Secure Media** feature is enabled, files under `mediafields/` automatically inherit the `ViewContent` permission of the associated content item. In other words, access to an attached file follows access to the content item that owns it.

This means you don't need to grant separate folder permissions for attached uploads. If a user can't view the content item, Secure Media also prevents access to the attached file URL.

Using the **Attached** editor requires the `ManageAttachedMediaFieldsFolder` permission. This permission is separate from the general `ManageMediaContent` permission and covers the `mediafields/` storage used by attached uploads.

Use the **Attached** editor when the file should belong to a specific content item and automatically follow that item's `ViewContent` permission.

### Recipe step: move-attached-media-fields

If you switch an existing Media Field from the **Standard** or **Gallery** editor to the **Attached** editor, existing field values still point to their current Media Library paths until you migrate them.

Use the `move-attached-media-fields` recipe step to move those referenced files into the attached media location and update the stored field paths on the affected content items.

The step:

- inspects content definitions for Media Fields that use the **Attached** editor,
- processes either the specified content types or all content types when no filter is provided,
- updates both latest and published versions of each content item,
- runs in an HTTP background job, and
- saves changes in batches of 50 content items.

Example:

```json
{
  "steps": [
   {
      "name": "move-attached-media-fields",
      "ContentTypes": [ "Article", "Report" ]
    }
  ]
}
```

Omit `ContentTypes` to evaluate every content type that contains a Media Field configured with the **Attached** editor.

## File Upload Limit

In ASP.NET Core, file upload size limits are enforced at multiple levels — FormOptions, Kestrel/IIS server settings, and sometimes controller-level attributes. By default:

- MultipartBodyLengthLimit (FormOptions) → 128 MB for multipart form sections.
- Kestrel MaxRequestBodySize → ~28.6 MB (30,000,000 bytes).
- IIS maxAllowedContentLength → ~28.6 MB unless overridden.

If a file exceeds these limits, you'll get errors like `InvalidDataException`: Multipart body length limit exceeded or HTTP 404.13 in IIS.

To increase the limit, you can use one of the following approaches:

1. IIS content length limit

    ```xml
    <system.webServer>
      <security>
        <requestFiltering>
          <requestLimits maxAllowedContentLength="50000000" />
        </requestFiltering>
      </security>
    </system.webServer>
    ```

2. ASP.NET Core Request length limit

    2.1 For application running on IIS

    ```csharp
    services.Configure<IISServerOptions>(options =>
    {
        options.MaxRequestBodySize = 50000000;
    });
    ```

    2.2 For application running on Kestrel

    ```csharp
    services.Configure<KestrelServerOptions>(options =>
    {
        options.Limits.MaxRequestBodySize = 50000000;
    });
    ```

3. Form's `MultipartBodyLengthLimit`

    ```csharp
    services.Configure<FormOptions>(options =>
    {
        options.ValueLengthLimit = 50000000;
        options.MultipartBodyLengthLimit = 50000000;
        options.MultipartHeadersLengthLimit = 50000000;
    });
    ```

## Videos

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/H0jBMH8tj3A" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/monQap7FuiU" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/LVsdTvurGEY" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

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

This video resizes images, builds asset URLs and uses the media tag helpers in templates.

<!-- video:media-in-templates -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/aGWXBEQEa-0" title="Media in Templates: Image Resizing, Asset URLs and Tag Helpers" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video makes PDF, Office and text documents of the media library searchable.

<!-- video:media-indexing -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/3XJtNZbw-xw" title="Search Media Files: Index PDF, Office and Text Documents" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video builds a product catalog with content types, categories and search.

<!-- video:build-a-product-catalog -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/8SKaGmirXX4" title="Build a Product Catalog: Types, Categories and Search" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

## Media Indexing

The base `Media Indexing` feature indexes media text stored by media fields. Additional file extraction is enabled by feature:

| Feature | File types |
|---|---|
| `OrchardCore.Media.Indexing.Pdf` | `.pdf` |
| `OrchardCore.Media.Indexing.Text` | `.txt`, `.md` |
| `OrchardCore.Media.Indexing.OpenXML` | `.docx`, `.pptx` |

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/BQHUlvPFRR4" frameborder="0" allow="accelerometer; autoplay; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/K0_i4vj00yM" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/bDxL2LPJPzk" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/Nb5GUqM7ZzI" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

## Credits

To index PDF files the [PdfPig library](https://github.com/UglyToad/PdfPig/) is used.
To index Microsoft Office files (i.e., .docx, .ppts) the [Open-XML-SDK](https://github.com/dotnet/Open-XML-SDK) is used.
