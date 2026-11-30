using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Settings",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The settings module creates site settings that other modules can contribute to.",
    Category = "Configuration",
    IsAlwaysEnabled = true
)]

[assembly: FeatureVideo("OrchardCore.Settings", "Site Settings: Name, Time Zone, Page Size and More", "https://www.youtube.com/watch?v=6jg2SpIKvVY")]
