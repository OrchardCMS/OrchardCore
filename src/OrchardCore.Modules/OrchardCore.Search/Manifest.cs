using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Search",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = "OrchardCore.Search",
    Name = "Search",
    Description = "Provides frontend search capabilities against indexes.",
    Category = "Search",
    Dependencies =
    [
        "OrchardCore.Indexing",
    ]
)]

[assembly: FeatureVideo("OrchardCore.Search", "Search: Add Site Search to Your Site", "https://www.youtube.com/watch?v=73AR8SVjZYQ")]
[assembly: FeatureVideo("OrchardCore.Search", "Site Search Settings: Index, Fields and Results Page", "https://www.youtube.com/watch?v=d3WzdaAHEw0")]
[assembly: FeatureVideo("OrchardCore.Search", "Implement Full-Text Search: From Index to Results Page", "https://www.youtube.com/watch?v=2TT3osinTII")]
