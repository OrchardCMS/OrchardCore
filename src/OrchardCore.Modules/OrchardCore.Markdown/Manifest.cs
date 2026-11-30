using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Markdown",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The markdown module enables content items to have markdown editors.",
    Dependencies = ["OrchardCore.ContentTypes", "OrchardCore.Shortcodes"],
    Category = "Content Management"
)]

[assembly: FeatureVideo("OrchardCore.Markdown", "Html and Markdown: Write the Body of Your Content", "https://www.youtube.com/watch?v=3clJc4yscS0")]
