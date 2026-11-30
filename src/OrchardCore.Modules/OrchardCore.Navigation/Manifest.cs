using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Navigation",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The Navigation module allows you to define menus and display them.",
    Category = "Navigation",
    IsAlwaysEnabled = true
)]

[assembly: FeatureVideo("OrchardCore.Navigation", "Navigation in Themes: Render Menus, Breadcrumbs and Pagers", "https://www.youtube.com/watch?v=AVmhUepSEgQ")]
