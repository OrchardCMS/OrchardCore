using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Html",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The Html module enables content items to have Html bodies.",
    Dependencies = ["OrchardCore.ContentTypes", "OrchardCore.Shortcodes"],
    Category = "Content Management"
)]

[assembly: FeatureVideo("OrchardCore.Html", "Html and Markdown: Write the Body of Your Content", "https://www.youtube.com/watch?v=3clJc4yscS0")]
