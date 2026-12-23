using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Menu",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The Menu module provides menu management features.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/design/menus/",
    Dependencies =
    [
        "OrchardCore.Contents",
        "OrchardCore.Title",
        "OrchardCore.Alias",
        "OrchardCore.Recipes.Core",
    ],
    Category = "Navigation"
)]
