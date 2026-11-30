using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Media",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = "OrchardCore.Media",
    Name = "Media",
    Description = "The media module adds media management support.",
    Dependencies =
    [
        "OrchardCore.ContentTypes"
    ],
    Category = "Content Management"
)]

[assembly: Feature(
    Id = "OrchardCore.Media.Indexing",
    Name = "Media Indexing",
    Description = "Provides a way to index media files with common format in search providers.",
    Dependencies =
    [
        "OrchardCore.Media"
    ],
    Category = "Search",
    EnabledByDependencyOnly = true
)]

[assembly: Feature(
    Id = "OrchardCore.Media.Indexing.Text",
    Name = "Text Media Indexing",
    Description = "Provides a way to index common text files like (.txt and .md) in search providers.",
    Dependencies =
    [
        "OrchardCore.Media.Indexing"
    ],
    Category = "Search"
)]

[assembly: Feature(
    Id = "OrchardCore.Media.Cache",
    Name = "Media Cache",
    Description = "The media cache module adds remote file store cache support.",
    Dependencies =
    [
        "OrchardCore.Media"
    ],
    Category = "Content Management"
)]

[assembly: Feature(
    Id = "OrchardCore.Media.Slugify",
    Name = "Media Slugify",
    Description = "The media slugify module transforms newly created folders and files into SEO-friendly versions by generating slugs.",
    Dependencies =
    [
        "OrchardCore.Media"
    ],
    Category = "Content Management"
)]

[assembly: Feature(
    Id = "OrchardCore.Media.Security",
    Name = "Secure Media",
    Description = "Adds permissions to restrict access to media folders.",
    Dependencies =
    [
        "OrchardCore.Media"
    ],
    After =
    [
        "OrchardCore.Users"
    ],
    Before =
    [
        "OrchardCore.Media"
    ],
    Category = "Content Management"
)]

[assembly: Feature(
    Id = "OrchardCore.Media.Tus",
    Name = "Media TUS Uploads",
    Description = "Enables resumable file uploads using the TUS protocol. When enabled, replaces the default chunked upload mechanism with the TUS standard, allowing uploads to be paused and resumed.",
    Dependencies =
    [
        "OrchardCore.Media"
    ],
    Category = "Content Management"
)]

[assembly: Feature(
    Id = "OrchardCore.Media.SignalR",
    Name = "Media SignalR",
    Description = "Enables real-time media updates via SignalR. When enabled, changes to media files and folders are broadcast to connected clients.",
    Dependencies =
    [
        "OrchardCore.Media",
        "OrchardCore.SignalR"
    ],
    Category = "Content Management"
)]

[assembly: FeatureVideo("OrchardCore.Media", "Media: Manage the Files of Your Site", "https://www.youtube.com/watch?v=rZ8-gT1Rcxg")]
[assembly: FeatureVideo("OrchardCore.Media", "Media Library: Upload, Organize and Reuse Files", "https://www.youtube.com/watch?v=96HKBh1upho")]
[assembly: FeatureVideo("OrchardCore.Media", "Media Field: Attach Images and Files to Content", "https://www.youtube.com/watch?v=5wbolSzAOpg")]
[assembly: FeatureVideo("OrchardCore.Media", "Media Profiles: Resize and Crop Images Consistently", "https://www.youtube.com/watch?v=kobmZSw_z_w")]
[assembly: FeatureVideo("OrchardCore.Media", "Media Settings: Options, Allowed Files and the Media API", "https://www.youtube.com/watch?v=8UT6FKmFhSo")]
[assembly: FeatureVideo("OrchardCore.Media", "Media Uploads: Slugified Names, Resumable Uploads and Live Updates", "https://www.youtube.com/watch?v=GPew_nIP47o")]
[assembly: FeatureVideo("OrchardCore.Media", "Media in Templates: Image Resizing, Asset URLs and Tag Helpers", "https://www.youtube.com/watch?v=aGWXBEQEa-0")]
[assembly: FeatureVideo("OrchardCore.Media.Indexing", "Search Media Files: Index PDF, Office and Text Documents", "https://www.youtube.com/watch?v=3XJtNZbw-xw")]
[assembly: FeatureVideo("OrchardCore.Media.Cache", "Media Cache: Purge the Local Copy of Remote Media", "https://www.youtube.com/watch?v=MTkbtx3ykaE")]
[assembly: FeatureVideo("OrchardCore.Media.Slugify", "Media Uploads: Slugified Names, Resumable Uploads and Live Updates", "https://www.youtube.com/watch?v=GPew_nIP47o")]
[assembly: FeatureVideo("OrchardCore.Media.Security", "Secure Media: Control Who Sees Each Media Folder", "https://www.youtube.com/watch?v=MD0S2Pc9Oo0")]
[assembly: FeatureVideo("OrchardCore.Media.Tus", "Media Uploads: Slugified Names, Resumable Uploads and Live Updates", "https://www.youtube.com/watch?v=GPew_nIP47o")]
