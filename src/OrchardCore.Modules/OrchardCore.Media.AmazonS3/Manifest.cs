using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Amazon S3 Media",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = "OrchardCore.Media.AmazonS3",
    Name = "Amazon Media Storage",
    Description = "Enables support for storing media files in Amazon S3.",
    Dependencies =
    [
        "OrchardCore.Media.Cache"
    ],
    Category = "Hosting"
)]

[assembly: Feature(
    Id = "OrchardCore.Media.AmazonS3.ImageCache",
    Name = "Amazon Media Image Cache",
    Description = "Provides storage of cached resized images within the Amazon S3 storage service.",
    Dependencies =
    [
        "OrchardCore.Media",
        "OrchardCore.Media.AmazonS3"
    ],
    Category = "Hosting"
)]

[assembly: Feature(
    Id = "OrchardCore.Media.AmazonS3.ImageSharpImageCache",
    Name = "Amazon Media Image Cache (Obsolete)",
    Description = "Obsolete legacy feature ID kept for backwards compatibility. Enables OrchardCore.Media.AmazonS3.ImageCache automatically.",
    Dependencies =
    [
        "OrchardCore.Media.AmazonS3.ImageCache"
    ],
    Category = "Hosting"
)]

[assembly: FeatureVideo("OrchardCore.Media.AmazonS3", "Amazon S3 Media Storage: Keep Media in an S3 Bucket", "https://www.youtube.com/watch?v=Y-kcW6Njz18")]
