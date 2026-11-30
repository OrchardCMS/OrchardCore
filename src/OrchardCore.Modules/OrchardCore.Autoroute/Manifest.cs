using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Autoroute",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "Provides a way to automatically generate routes for content items based on their content type and title.",
    Dependencies =
    [
        "OrchardCore.ContentTypes",
        "OrchardCore.HomeRoute",
    ],
    Category = "Navigation"
)]

[assembly: FeatureVideo("OrchardCore.Autoroute", "Autoroute: Friendly URLs for Your Content Items", "https://www.youtube.com/watch?v=9mH6pyzOCw8")]
[assembly: FeatureVideo("OrchardCore.Autoroute", "Autoroute Patterns: Generate URLs With Liquid", "https://www.youtube.com/watch?v=qJ_2eVT852Y")]
