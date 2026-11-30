using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Themes",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The Themes modules allows you to specify the Front and the Admin theme.",
    Dependencies = ["OrchardCore.Admin"],
    Category = "Theming"
)]

[assembly: FeatureVideo("OrchardCore.Themes", "Themes: Change the Look of Your Site", "https://www.youtube.com/watch?v=gi1KWyaQ7mI")]
