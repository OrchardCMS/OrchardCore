using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Rules",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = "OrchardCore.Rules",
    Name = "Rules",
    Description = "The Rules module adds rule building capabilities.",
    Dependencies =
    [
        "OrchardCore.Scripting"
    ],
    Category = "Infrastructure"
)]

[assembly: FeatureVideo("OrchardCore.Rules", "Rules: Conditions That Decide When a Layer Shows", "https://www.youtube.com/watch?v=hBkhnyMqNW8")]
