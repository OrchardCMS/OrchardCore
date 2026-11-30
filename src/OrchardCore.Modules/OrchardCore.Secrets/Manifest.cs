using OrchardCore.Modules.Manifest;

[assembly: Module(
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Name = "Secrets",
    Id = "OrchardCore.Secrets",
    Description = "Provides secure storage and management of sensitive data such as passwords, API keys, and certificates.",
    Category = "Security"
)]

[assembly: FeatureVideo("OrchardCore.Secrets", "Secrets: Store Passwords and API Keys Safely", "https://www.youtube.com/watch?v=6e4X3KDbogs")]
[assembly: FeatureVideo("OrchardCore.Secrets", "Secrets in Your Module: Offer Secret Inputs in Your Settings", "https://www.youtube.com/watch?v=0xHGH85UjSE")]
