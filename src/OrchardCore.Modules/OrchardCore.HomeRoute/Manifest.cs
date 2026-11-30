using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Home Route",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = "OrchardCore.HomeRoute",
    Name = "Home Route",
    Description = "Provides a way to set the route corresponding to the homepage of the site",
    Category = "Infrastructure"
)]

[assembly: FeatureVideo("OrchardCore.HomeRoute", "Home Page: Choose What Your Site Shows First", "https://www.youtube.com/watch?v=8Qm1voUuZW8")]
