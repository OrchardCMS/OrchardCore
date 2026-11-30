using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Lucene",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = "OrchardCore.Lucene",
    Name = "Lucene",
    Description = "Creates Lucene indexes to support search scenarios, introduces a preconfigured container-enabled content type.",
    Dependencies =
    [
        "OrchardCore.Queries.Core",
        "OrchardCore.Indexing",
        "OrchardCore.ContentTypes",
    ],
    Category = "Search"
)]

[assembly: Feature(
    Id = "OrchardCore.Search.Lucene",
    Name = "Lucene (Obsolete)",
    Description = "Obsolete legacy feature ID kept for backwards compatibility. Enables OrchardCore.Lucene automatically.",
    Dependencies = ["OrchardCore.Lucene"],
    Category = "Search"
)]

[assembly: Feature(
    Id = "OrchardCore.Search.Lucene.Worker",
    Name = "Lucene Worker",
    Description = "Provides a background task to keep local indices in sync with other instances.",
    Dependencies = ["OrchardCore.Search.Lucene"],
    Category = "Search"
)]

[assembly: Feature(
    Id = "OrchardCore.Search.Lucene.ContentPicker",
    Name = "Lucene Content Picker",
    Description = "Provides a Lucene content picker field editor.",
    Dependencies = ["OrchardCore.Search.Lucene", "OrchardCore.ContentFields"],
    Category = "Search"
)]

[assembly: FeatureVideo("OrchardCore.Lucene", "Lucene: Full-Text Search With No External Service", "https://www.youtube.com/watch?v=RLkyujWEYRY")]
[assembly: FeatureVideo("OrchardCore.Lucene", "Lucene Query Syntax: Write Precise Search Queries", "https://www.youtube.com/watch?v=Q7wsGKFBbMw")]
