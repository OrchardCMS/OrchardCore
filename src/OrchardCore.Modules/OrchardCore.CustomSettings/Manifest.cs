using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Custom Settings",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The custom settings modules enables content types to become custom site settings.",
    Dependencies = ["OrchardCore.Contents"],
    Category = "Settings"
)]

[assembly: FeatureVideo("OrchardCore.CustomSettings", "Custom Settings: Turn a Content Type Into Site Settings", "https://www.youtube.com/watch?v=f0x_gSmC4JA")]
