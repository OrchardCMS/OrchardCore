using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Elasticsearch",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = "OrchardCore.Elasticsearch",
    Name = "Elasticsearch",
    Description = "Creates Elasticsearch indexes to support search scenarios, introduces a preconfigured container-enabled content type.",
    Dependencies =
    [
        "OrchardCore.Queries.Core",
        "OrchardCore.Indexing",
        "OrchardCore.ContentTypes",
    ],
    Category = "Search"
)]

[assembly: Feature(
    Id = "OrchardCore.Search.Elasticsearch",
    Name = "Elasticsearch (Obsolete)",
    Description = "Obsolete legacy feature ID kept for backwards compatibility. Enables OrchardCore.Elasticsearch automatically.",
    Dependencies = ["OrchardCore.Elasticsearch"],
    Category = "Search"
)]

[assembly: Feature(
    Id = "OrchardCore.Search.Elasticsearch.Worker",
    Name = "Elasticsearch Worker",
    Description = "Provides a background task to keep indices in sync with other instances.",
    Dependencies = ["OrchardCore.Search.Elasticsearch"],
    Category = "Search"
)]

[assembly: Feature(
    Id = "OrchardCore.Search.Elasticsearch.ContentPicker",
    Name = "Elasticsearch Content Picker",
    Description = "Provides a Elasticsearch content picker field editor.",
    Dependencies = ["OrchardCore.Search.Elasticsearch", "OrchardCore.ContentFields"],
    Category = "Search"
)]

[assembly: FeatureVideo("OrchardCore.Elasticsearch", "Elasticsearch: Search Indexes on an Elasticsearch Server", "https://www.youtube.com/watch?v=Nmv3RxGGVgk")]
