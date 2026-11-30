using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Setup",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The setup module is creating the application's setup experience.",
    Dependencies = ["OrchardCore.Recipes"],
    Category = "Infrastructure"
)]

[assembly: FeatureVideo("OrchardCore.Setup", "Setup: Install Your First Orchard Core Site", "https://www.youtube.com/watch?v=0SlLT1du0A0")]
