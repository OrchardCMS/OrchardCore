using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Reverse Proxy Configuration",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "Enables configuration of hosting scenarios with a reverse proxy",
    Category = "Infrastructure"
)]

[assembly: FeatureVideo("OrchardCore.ReverseProxy", "Reverse Proxy Settings: Run Behind a Load Balancer", "https://www.youtube.com/watch?v=VvFU3NBn-9M")]
