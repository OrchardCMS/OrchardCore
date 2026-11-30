using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Taxonomies",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = "OrchardCore.Taxonomies",
    Name = "Taxonomies",
    Description = "The taxonomies module provides a way to categorize content items.",
    Dependencies = ["OrchardCore.ContentTypes"],
    Category = "Content Management"
)]

[assembly: Feature(
    Id = "OrchardCore.Taxonomies.ContentsAdminList",
    Name = "Taxonomies Contents List Filters",
    Description = "Provides taxonomy filters in the contents list.",
    Dependencies = ["OrchardCore.Taxonomies"],
    Category = "Content Management"
)]

[assembly: FeatureVideo("OrchardCore.Taxonomies", "Taxonomies: Categorize Your Content", "https://www.youtube.com/watch?v=ZamtKKu53Lo")]
[assembly: FeatureVideo("OrchardCore.Taxonomies", "Taxonomies: Create a Taxonomy and Organize Its Terms", "https://www.youtube.com/watch?v=3VE0pO491kw")]
[assembly: FeatureVideo("OrchardCore.Taxonomies", "Taxonomy Field: Categories and Tags on Your Content", "https://www.youtube.com/watch?v=Ev9Ie1MVrhM")]
[assembly: FeatureVideo("OrchardCore.Taxonomies", "Taxonomies: Term Pages That List Their Content", "https://www.youtube.com/watch?v=NmtoLt7F65o")]
[assembly: FeatureVideo("OrchardCore.Taxonomies", "Taxonomies in Code: Query Content Items by Term", "https://www.youtube.com/watch?v=hwRD0KJ3e4o")]
[assembly: FeatureVideo("OrchardCore.Taxonomies.ContentsAdminList", "Taxonomies: Filter the Content Items List by Term", "https://www.youtube.com/watch?v=YthQGl_C0B0")]
