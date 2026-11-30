using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Resources",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The Resources module allows you to declare scripts and stylesheets.",
    Category = "Theming",
    IsAlwaysEnabled = true
)]

[assembly: FeatureVideo("OrchardCore.Resources", "Resources: Declare and Include Scripts and Stylesheets", "https://www.youtube.com/watch?v=Iy_tJVNDFRs")]
