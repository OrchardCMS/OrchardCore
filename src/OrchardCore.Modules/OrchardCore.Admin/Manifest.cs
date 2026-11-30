using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Admin",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "Creates an admin section for the site.",
    Category = "Infrastructure",
    Dependencies =
    [
        "OrchardCore.Resources",
        "OrchardCore.Settings"
    ]
)]

[assembly: FeatureVideo("OrchardCore.Admin", "The Admin: Find Your Way Around Orchard Core", "https://www.youtube.com/watch?v=hQPLynQAPeY")]
[assembly: FeatureVideo("OrchardCore.Admin", "Admin Settings: Tailor the Admin for Your Editors", "https://www.youtube.com/watch?v=_87tZ98HO58")]
