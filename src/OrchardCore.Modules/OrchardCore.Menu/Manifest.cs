using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Menu",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The Menu module provides menu management features.",
    Dependencies =
    [
        "OrchardCore.Contents",
        "OrchardCore.Title",
        "OrchardCore.Alias",
        "OrchardCore.Recipes.Core",
    ],
    Category = "Navigation"
)]

[assembly: FeatureVideo("OrchardCore.Menu", "Menus: Build the Navigation of Your Site", "https://www.youtube.com/watch?v=cXMmkEd_-SA")]
[assembly: FeatureVideo("OrchardCore.Menu", "Menu Items: Links, Content Items, HTML and Permissions", "https://www.youtube.com/watch?v=1JPj2SdNV0c")]
